using GeodesicGrid;
using Kethane.UserInterface;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using Kethane.PartModules;

namespace Kethane.VesselModules
{
public class KethaneVesselScanner : VesselModule
{
	List<KethaneDetector> detectors;
	List<KethaneProtoDetector> protoDetectors;
	List<IKethaneBattery> batteryList = new List<IKethaneBattery> ();
	// what batteryList was made from: null for the parts of a loaded vessel
	ProtoVessel batterySource;

	AudioSource PingEmpty;
	AudioSource PingDeposit;

	bool started;
	bool isScanning;
	double generatorEC;
	// of all solar panels, in the sun at the distance of the home world
	double solarEC;
	// average light on a panel that does not turn to the sun (as for a stock
	// spherical panel)
	const double FixedPanel = 0.25;
	int planetLayerMask;

	// In time warp the track between two physics steps is filled in. More looks
	// than this per step are only needed at warp speeds of 100,000x and up.
	const int MaxLooks = 200;
	readonly List<Cell> cells = new List<Cell> ();

	const string ElectricCharge = "ElectricCharge";

	void FindDetectors ()
	{
		detectors = vessel.FindPartModulesImplementing<KethaneDetector>();
		protoDetectors = new List<KethaneProtoDetector>();
		foreach (var det in detectors) {
			det.scanner = new KethaneProtoDetector(det, this);
			protoDetectors.Add (det.scanner);
		}
	}

	void FindBatteries ()
	{
		batteryList.Clear ();
		batterySource = vessel.loaded ? null : vessel.protoVessel;
		if (vessel.loaded) {
			foreach (var p in vessel.parts) {
				var res = p.Resources.Get (ElectricCharge);
				if (res != null) {
					batteryList.Add (new KethaneBattery (res));
				}
			}
		} else {
			foreach (var p in vessel.protoVessel.protoPartSnapshots) {
				foreach (var res in p.resources) {
					if (res.resourceName == ElectricCharge) {
						batteryList.Add (new KethaneProtoBattery (res));
					}
				}
			}
			FindSolarPanels ();
			FindFieldsOfView ();
		}
	}

	// Really don't want to deal with anything that consumes resources to
	// create EC or that produces anything other than EC (better to pretend
	// those modules simply shut down than to break how they work)
	static bool ProducesOnlyEC (ModuleResourceHandler resHandler)
	{
		return resHandler.inputResources.Count == 0
			&& resHandler.outputResources.Count == 1
			&& resHandler.outputResources[0].name == ElectricCharge;
	}

	void FindGenerators ()
	{
		var generators = vessel.FindPartModulesImplementing<ModuleGenerator>();
		generatorEC = 0;
		for (int i = generators.Count; i-- > 0; ) {
			var gen = generators[i];
			var resHandler = gen.resHandler;
			bool active = (gen.moduleIsEnabled
						   && (gen.isAlwaysActive || gen.generatorIsActive));
			if (active && ProducesOnlyEC (resHandler)) {
				generatorEC += resHandler.outputResources[0].rate;
			}
		}
	}

	// The solar panels of an unloaded vessel, from what was saved. Not what
	// they gave when the vessel was left: it may have been in the shadow then.
	void FindSolarPanels ()
	{
		solarEC = 0;
		foreach (var p in vessel.protoVessel.protoPartSnapshots) {
			var prefab = p.partInfo != null ? p.partInfo.partPrefab : null;
			if (prefab == null) {
				continue;
			}
			// the saved modules are in the order of the part's own modules
			for (int i = 0; i < p.modules.Count && i < prefab.Modules.Count; i++) {
				var panel = prefab.Modules[i] as ModuleDeployableSolarPanel;
				if (panel == null || panel.resourceName != ElectricCharge
					|| p.modules[i].moduleName != panel.moduleName
					|| p.modules[i].moduleValues.GetValue ("deployState") != "EXTENDED") {
					continue;
				}
				solarEC += panel.chargeRate * (panel.isTracking ? 1 : FixedPanel);
			}
		}
	}

	// The field of view is a property of the part and not saved with the vessel,
	// so that vessels from older versions have it too.
	void FindFieldsOfView ()
	{
		if (protoDetectors == null) {
			return;
		}
		var views = new List<float> ();
		foreach (var p in vessel.protoVessel.protoPartSnapshots) {
			var prefab = p.partInfo != null ? p.partInfo.partPrefab : null;
			if (prefab == null) {
				continue;
			}
			foreach (var detector in prefab.Modules.OfType<KethaneDetector> ()) {
				views.Add (detector.FieldOfView);
			}
		}
		// the detectors are saved in the order of the parts
		for (int i = 0; i < protoDetectors.Count && views.Count == protoDetectors.Count; i++) {
			protoDetectors[i].FieldOfView = views[i];
		}
	}

	// Strength of the sunlight, compared with the home world
	double SunStrength (CelestialBody sun)
	{
		// the home world, or the planet it is a moon of
		var home = Planetarium.fetch.Home;
		while (home.referenceBody != null && home.referenceBody != home
			   && home.referenceBody != sun) {
			home = home.referenceBody;
		}
		double distance = (sun.position - vessel.transform.position).magnitude;
		if (home.orbit == null || distance <= 0) {
			return 0;
		}
		double ratio = home.orbit.semiMajorAxis / distance;
		return ratio * ratio;
	}

	public void UpdateDetecting ()
	{
		// FixedUpdate will set to the correct value, but need to ensure
		// FixedUpdate gets run at least once.
		isScanning = true;
	}

	public override bool ShouldBeActive ()
	{
		bool active = base.ShouldBeActive ();
		active &= (!started || isScanning);
		return active;
	}

	void onVesselCreate (Vessel v)
	{
		if (v == vessel) {
			GameEvents.onVesselCreate.Remove (onVesselCreate);
			FindBatteries ();
		}
	}

	protected override void OnLoad (ConfigNode node)
	{
		protoDetectors = new List<KethaneProtoDetector> ();
		for (int i = 0; i < node.nodes.Count; i++) {
			ConfigNode n = node.nodes[i];
			if (n.name == "Detector") {
				var det = new KethaneProtoDetector (n, this);
				protoDetectors.Add (det);
			}
		}
		generatorEC = Misc.Parse (node.GetValue ("generatorEC"), 0.0);

		GameEvents.onVesselCreate.Remove (onVesselCreate);
		GameEvents.onVesselCreate.Add (onVesselCreate);

		// ensure the scanner runs at least once when the vessel is not loaded
		isScanning = true;
	}

	protected override void OnSave (ConfigNode node)
	{
		if (protoDetectors == null) {
			return;
		}
		if (vessel.loaded) {
			// need to find out what generators are available before saving,
			// but only when loaded as unloaded vessels already have
			// generatorEC set.
			FindGenerators ();
		}
		node.AddValue ("generatorEC", generatorEC);
		for (int i = 0; i < protoDetectors.Count; i++) {
			protoDetectors[i].Save (node);
		}
	}

	void onVesselWasModified (Vessel v)
	{
		// an unloaded vessel has no parts to look at, only what was saved
		if (v == vessel && v.loaded) {
			FindDetectors ();
			FindBatteries ();
		}
	}

	protected override void OnAwake ()
	{
		GameEvents.onVesselWasModified.Add (onVesselWasModified);
		planetLayerMask = 1 << LayerMask.NameToLayer("Scaled Scenery");
	}

	void OnDestroy ()
	{
		GameEvents.onVesselWasModified.Remove (onVesselWasModified);
		GameEvents.onVesselCreate.Remove (onVesselCreate);
	}

	bool ValidVesselType (VesselType type)
	{
		switch (type) {
			case VesselType.Debris:
			case VesselType.Probe:
			case VesselType.Relay:
			case VesselType.Rover:
			case VesselType.Lander:
			case VesselType.Ship:
			case VesselType.Plane:
			case VesselType.Station:
			case VesselType.Base:
				return true;
			default:
				// asteroids, kerbals, flags, deployed science, loose parts
				return false;
		}
	}

	protected override void OnStart ()
	{
		started = true;

		if (!ValidVesselType (vessel.vesselType)) {
			vessel.vesselModules.Remove (this);
			Destroy (this);
			return;
		}

		PingEmpty = CreatePing ("Kethane/Sounds/echo_empty");
		PingDeposit = CreatePing ("Kethane/Sounds/echo_deposit");
	}

	// On an object of its own: the vessel's object is also its root part's, and
	// Part.Start sets the first AudioSource it finds there to loop.
	AudioSource CreatePing (string url)
	{
		var pingObject = new GameObject ("KethanePing");
		pingObject.transform.SetParent (transform, false);
		var ping = pingObject.AddComponent<AudioSource>();
		ping.clip = GameDatabase.Instance.GetAudioClip (url);
		ping.playOnAwake = false;
		ping.loop = false;
		return ping;
	}

	public override void OnLoadVessel ()
	{
		FindDetectors ();
		FindBatteries ();
	}

	public override void OnUnloadVessel ()
	{
		FindGenerators ();
	}

	double DrawEC (double amount)
	{
		// The batteries are drained directly (also on unloaded vessels) and
		// not through Part.RequestResource, which handles the cheat itself.
		if (CheatOptions.InfiniteElectricity) {
			return amount;
		}
		double availEC = 0;
		for (int i = batteryList.Count; i-- > 0; ) {
			if (batteryList[i].flowState) {
				availEC += batteryList[i].amount;
			}
		}
		if (amount >= availEC) {
			amount = availEC;
			if (availEC > 0) {
				for (int i = batteryList.Count; i-- > 0; ) {
					// locked batteries keep their charge
					if (batteryList[i].flowState) {
						batteryList[i].amount = 0;
					}
				}
			}
		} else {
			for (int i = batteryList.Count; i-- > 0; ) {
				var bat = batteryList[i];
				if (bat.flowState) {
					double bamt = bat.amount;
					double amt = amount * bamt / availEC;
					if (amt > bamt) {
						amt = bamt;
					}
					bat.amount = bamt - amt;
				}
			}
		}
		return amount;
	}

	double PushEC (double amount)
	{
		double availEC = 0;
		for (int i = batteryList.Count; i-- > 0; ) {
			if (batteryList[i].flowState) {
				availEC += batteryList[i].maxAmount - batteryList[i].amount;
			}
		}
		if (amount >= availEC) {
			amount = availEC;
			if (availEC > 0) {
				for (int i = batteryList.Count; i-- > 0; ) {
					// locked batteries are not charged
					if (batteryList[i].flowState) {
						batteryList[i].amount = batteryList[i].maxAmount;
					}
				}
			}
		} else {
			for (int i = batteryList.Count; i-- > 0; ) {
				var bat = batteryList[i];
				if (bat.flowState) {
					double bamt = bat.amount;
					double max = bat.maxAmount - bamt;
					double amt = amount * max / availEC;
					if (amt > max) {
						amt = max;
					}
					bat.amount = bamt + amt;
				}
			}
		}
		return amount;
	}

	void RunGenerators ()
	{
		PushEC (generatorEC * TimeWarp.fixedDeltaTime);
	}

	void RunSolarPanels ()
	{
		float distance = float.MaxValue;
		var target = Planetarium.fetch.Sun;
		var tgtScaled = target.scaledBody.transform;
		var pos = ScaledSpace.LocalToScaledSpace(vessel.transform.position);
		var tgt = ScaledSpace.LocalToScaledSpace(target.transform.position);
		Ray ray = new Ray(pos, (tgt - pos).normalized);
		RaycastHit hit;
		if (!Physics.Raycast (ray, out hit, distance, planetLayerMask)
			|| hit.transform == tgtScaled) {
			PushEC (solarEC * SunStrength (target) * TimeWarp.fixedDeltaTime);
		}
	}

	// Scans the track of the last seconds, or only what is below the vessel now
	// if it is not on rails (steps are short then).
	void Scan (KethaneProtoDetector detector, double altitude, double seconds, ref bool found, ref bool foundDeposit)
	{
		var body = vessel.mainBody;
		double halfAngle = ScanArea.GetHalfAngle (body.Radius, altitude, detector.FieldOfView);
		if (!vessel.packed || vessel.LandedOrSplashed || vessel.orbit == null || vessel.orbit.referenceBody != body) {
			var direction = body.transform.InverseTransformPoint (vessel.transform.position);
			ScanCells (detector, direction, halfAngle, ref found, ref foundDeposit);
			return;
		}

		double now = Planetarium.GetUniversalTime ();
		// about how far the vessel moved over the ground, in radians
		double distance = Math.Max (body.Radius, vessel.orbit.getRelativePositionAtUT (now).magnitude);
		double travelled = seconds * (vessel.orbit.getOrbitalVelocityAtUT (now).magnitude / distance + Math.Abs (TurnRate (body)));
		// overlap the looks, so that the edges of the track are straight
		double spacing = Math.Max (halfAngle * 0.5, Math.PI / 180);
		int looks = (int) Math.Min (MaxLooks, Math.Ceiling (travelled / spacing));
		looks = Math.Max (1, looks);
		for (int i = 0; i < looks; i++) {
			double ago = seconds * i / looks;
			var position = vessel.orbit.getRelativePositionAtUT (now - ago);
			double height = position.magnitude - body.Radius;
			// the first look is now, which has been checked already
			if (i > 0 && (height <= 0 || height >= detector.DetectingHeight)) {
				continue;
			}
			// orbits have y and z swapped
			Vector3 direction = body.transform.InverseTransformDirection (position.xzy);
			direction = TurnBack (direction, ago * TurnRate (body));
			if (i > 0) {
				halfAngle = ScanArea.GetHalfAngle (body.Radius, height, detector.FieldOfView);
			}
			ScanCells (detector, direction, halfAngle, ref found, ref foundDeposit);
		}
	}

	// radians per second, to the east
	static double TurnRate (CelestialBody body)
	{
		return body.rotates && body.rotationPeriod != 0 ? 2 * Math.PI / body.rotationPeriod : 0;
	}

	// The body was turned less far to the east before, so the same place in the
	// sky was above a place further east.
	static Vector3 TurnBack (Vector3 direction, double angle)
	{
		float sin = (float) Math.Sin (angle);
		float cos = (float) Math.Cos (angle);
		return new Vector3 (direction.x * cos - direction.z * sin, direction.y, direction.x * sin + direction.z * cos);
	}

	void ScanCells (KethaneProtoDetector detector, Vector3 direction, double halfAngle, ref bool found, ref bool foundDeposit)
	{
		var body = vessel.mainBody;
		ScanArea.Find (direction, halfAngle, cells);
		for (int j = detector.resources.Count; j-- > 0; ) {
			var data = KethaneData.Current.GetBodyData (detector.resources[j], body);
			if (data == null) {
				continue;
			}
			for (int i = 0; i < cells.Count; i++) {
				var cell = cells[i];
				if (data.IsCellScanned (cell)) {
					continue;
				}
				data.ScanCell (cell);
				found = true;
				if (data.Resources.GetQuantity (cell) != null) {
					foundDeposit = true;
				}
				if (MapOverlay.Instance != null) {
					MapOverlay.Instance.RefreshCellColor (cell, body);
				}
			}
		}
	}

	void FixedUpdate ()
	{
		if (protoDetectors == null) {
			return;
		}

		// The parts are gone once the vessel unloads, and KSP only makes the
		// saved version after OnUnloadVessel.
		if (batterySource != (vessel.loaded ? null : vessel.protoVessel)) {
			FindBatteries ();
		}

		double Altitude = vessel.getTrueAltitude ();
		var detected = false;
		var ping = false;
		isScanning = false;
		for (int i = protoDetectors.Count; i-- > 0; ) {
			var detector = protoDetectors[i];
			if (!detector.IsDetecting) {
				continue;
			}
			isScanning = true;
			if (Altitude < detector.DetectingHeight) {
				double req = detector.PowerConsumption * TimeWarp.fixedDeltaTime;
				double drawn = DrawEC (req);
				detector.powerRatio = req > 0 ? drawn / req : 1;

				detector.TimerEcho += TimeWarp.fixedDeltaTime * detector.powerRatio;
				var TimerThreshold = detector.DetectingPeriod * (1 + Altitude * 2e-6);
				if (detector.TimerEcho >= TimerThreshold && KethaneData.Current != null) {
					// the seconds with power since the last scan
					Scan (detector, Altitude, detector.TimerEcho, ref ping, ref detected);
					detector.TimerEcho = 0;
				}
			}
		}
		if (ping && KethaneDetector.ScanningSound
			&& vessel == FlightGlobals.ActiveVessel) {
			(detected ? PingDeposit : PingEmpty).Play();
		}

		// when the vessel is loaded, let KSP deal with power generation
		if (!vessel.loaded) {
			RunGenerators ();
			if (solarEC > 0) {
				RunSolarPanels ();
			}
		}
	}
}
}
