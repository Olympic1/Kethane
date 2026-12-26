using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Modules.Converter;
using Kethane.Modules.Detector;
using Kethane.Modules.Drill;
using Kethane.Modules.Turbine;
using Kethane.Utilities;
using Kethane.Windows.Map;
using UnityEngine;

namespace Kethane.Vessels.Scanning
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
	internal const double FixedPanel = 0.25;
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
	internal static bool ProducesOnlyEC (ModuleResourceHandler resHandler)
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
	internal static double SunStrength (Vessel vessel, CelestialBody sun)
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
			PushEC (solarEC * SunStrength (vessel, target) * TimeWarp.fixedDeltaTime);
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
	internal static double TurnRate (CelestialBody body)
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

// Drills, converters and generators only run while their vessel is loaded. This
// makes up for the time that it was not, once the player is back.
public class KethaneAwayWorker : VesselModule
{
	// when the equipment last ran by itself
	[KSPField (isPersistant = true)]
	public double LastWorked;

	// the seconds that still have to be made up for
	[KSPField (isPersistant = true)]
	public double Away;

	// after unpacking, for the vessel to come to rest and the ground to be there
	const float SettleTime = 1;
	float settled;

	public override Activation GetActivation ()
	{
		return Activation.FlightScene | Activation.LoadedVessels;
	}

	void FixedUpdate ()
	{
		if (!vessel.loaded || KethaneData.Current == null) {
			return;
		}
		double now = Planetarium.GetUniversalTime ();
		double gap = now - LastWorked;
		// 0: a new vessel, or one from before this was there
		if (LastWorked > 0 && gap > 1 + 2 * TimeWarp.fixedDeltaTime) {
			Away += gap;
		}
		LastWorked = now;

		settled = vessel.packed ? 0 : settled + Time.fixedDeltaTime;
		if (Away > 0 && settled >= SettleTime) {
			double seconds = Away;
			Away = 0;
			CatchUp (seconds);
		}
	}

	void CatchUp (double seconds)
	{
		var work = new AwayWork ();
		foreach (var part in vessel.parts) {
			foreach (var module in part.Modules) {
				(module as KethaneExtractor)?.AddWork (work);
				(module as KethaneConverter)?.AddWork (work);
				(module as KethaneGenerator)?.AddWork (work);
			}
		}
		if (work.IsEmpty) {
			return;
		}
		AddPowerSupply (work);
		SetDaylight (work, seconds);
		work.Run (seconds);
		var changes = work.Apply ();

		Debug.Log ($"[Kethane] {vessel.vesselName} worked for {seconds:F0}s while away: {string.Join (", ", changes.Select (c => $"{c.Key} {c.Value:F1}").ToArray ())}");
		var lines = changes.Where (c => c.Key != "ElectricCharge" && Math.Abs (c.Value) >= 0.5)
			.Select (c => Texts.Format ("Away_Change", Texts.ResourceName (c.Key), c.Value.ToString ("+#,##0;-#,##0"))).ToArray ();
		if (lines.Length > 0) {
			var time = KSPUtil.PrintDateDeltaCompact (seconds, true, seconds < 3600);
			ScreenMessages.PostScreenMessage (Texts.Format ("Away_Worked", vessel.GetDisplayName (), time) + "\n" + string.Join ("\n", lines), 10, ScreenMessageStyle.UPPER_CENTER);
		}
	}

	// Only what makes nothing but electric charge, as for scanning vessels
	void AddPowerSupply (AwayWork work)
	{
		double steady = 0;
		foreach (var generator in vessel.FindPartModulesImplementing<ModuleGenerator> ()) {
			if (generator.moduleIsEnabled && (generator.isAlwaysActive || generator.generatorIsActive)
				&& KethaneVesselScanner.ProducesOnlyEC (generator.resHandler)) {
				steady += generator.resHandler.outputResources[0].rate;
			}
		}
		double solar = 0;
		foreach (var panel in vessel.FindPartModulesImplementing<ModuleDeployableSolarPanel> ()) {
			if (panel.resourceName == "ElectricCharge" && panel.deployState == ModuleDeployablePart.DeployState.EXTENDED) {
				solar += panel.chargeRate * (panel.isTracking ? 1 : KethaneVesselScanner.FixedPanel);
			}
		}
		var battery = work.GetStore (vessel.rootPart, "ElectricCharge");
		if (steady > 0) {
			work.AddProcess ().Add (battery, steady, true);
		}
		if (solar > 0) {
			work.AddProcess (true).Add (battery, solar * KethaneVesselScanner.SunStrength (vessel, Planetarium.fetch.Sun), true);
		}
	}

	// Day and night on the ground, or the shadow of the body in orbit
	void SetDaylight (AwayWork work, double seconds)
	{
		var sun = Planetarium.fetch.Sun;
		var body = vessel.mainBody;
		if (body == sun) {
			return;
		}
		if (!vessel.LandedOrSplashed) {
			var orbit = vessel.orbit;
			if (orbit != null && orbit.eccentricity < 1) {
				double shadow = Math.Asin (Math.Min (1, body.Radius / orbit.semiMajorAxis));
				work.SetDaylight (0, Math.PI - shadow, 2 * Math.PI / orbit.period, seconds);
			}
			return;
		}

		// the planet, for a moon
		var planet = body;
		while (planet.referenceBody != null && planet.referenceBody != planet && planet.referenceBody != sun) {
			planet = planet.referenceBody;
		}
		const double rad = Math.PI / 180;
		double turn = KethaneVesselScanner.TurnRate (body);
		if (planet.orbit != null && planet.orbit.eccentricity < 1) {
			turn -= 2 * Math.PI / planet.orbit.period;
		}
		// from noon to sunset, as an angle
		double cos = -Math.Tan (vessel.latitude * rad) * Math.Tan (body.GetLatitude (sun.position) * rad);
		double noon = (vessel.longitude - body.GetLongitude (sun.position)) * rad;
		work.SetDaylight (noon, Math.Acos (Math.Max (-1, Math.Min (1, cos))), turn, seconds);
	}
}

// The work of a vessel over a long time, without going through every second: it
// looks at what limits each process, and jumps to the next moment that something
// runs out, fills up, or the sun rises or sets.
internal class AwayWork
{
	internal class Store
	{
		public string Name;
		public double Start;
		public double Amount;
		public double Max;
		// how fast its users and makers may run, from 0 to 1, when it is empty or full
		public double EmptyLimit;
		public double FullLimit = 1;
		public double Net;
		// puts the change in the game, and returns what really changed
		public Func<double, double> Apply;

		double Margin { get { return 1e-9 * Math.Max (1, Start); } }
		public bool IsEmpty { get { return Amount <= Margin; } }
		public bool IsFull { get { return Amount >= Max - Margin; } }
	}

	internal struct Flow
	{
		public Store Store;
		// per second, negative for what is used
		public double Rate;
		// does not hold up the process: more than fits is lost
		public bool Optional;
	}

	internal class Process
	{
		public readonly List<Flow> Flows = new List<Flow> ();
		public bool NeedsSun;
		public double Speed;

		public void Add (Store store, double rate, bool optional = false)
		{
			if (rate != 0) {
				Flows.Add (new Flow { Store = store, Rate = rate, Optional = optional });
			}
		}

		// the speed that all stores allow, leaving out one side of one of them
		public double GetSpeed (bool sun, Store except, bool exceptFull)
		{
			double speed = NeedsSun && !sun ? 0 : 1;
			for (int i = 0; i < Flows.Count; i++) {
				var flow = Flows[i];
				bool full = flow.Rate > 0;
				if (flow.Optional || flow.Store == except && full == exceptFull) {
					continue;
				}
				speed = Math.Min (speed, full ? flow.Store.FullLimit : flow.Store.EmptyLimit);
			}
			return speed;
		}
	}

	// Enough for years of days and nights. If it is not, the rest of the time is
	// left out: better too little than too much.
	const int MaxJumps = 100000;
	const double MaxDays = 2500;
	const double MinJump = 0.02;

	readonly List<Store> stores = new List<Store> ();
	readonly List<Process> processes = new List<Process> ();

	bool sun = true;
	double lightTime = double.PositiveInfinity;
	double darkTime;
	double untilChange = double.PositiveInfinity;

	public bool IsEmpty { get { return processes.Count == 0; } }

	public Process AddProcess (bool needsSun = false)
	{
		var process = new Process { NeedsSun = needsSun };
		processes.Add (process);
		return process;
	}

	public Store AddStore (string name, double amount, double max, Func<double, double> apply)
	{
		var store = new Store { Name = name, Start = amount, Amount = amount, Max = max, Apply = apply };
		stores.Add (store);
		return store;
	}

	// All the tanks that the first part to ask for it can reach
	public Store GetStore (Part part, string resource)
	{
		var store = stores.Find (s => s.Name == resource);
		if (store == null) {
			double amount, space, max;
			part.GetConnectedResourceTotals (resource, out amount, out max, true);
			// not when pulling, the amount is the free space
			part.GetConnectedResourceTotals (resource, out space, out max, false);
			store = AddStore (resource, amount, amount + space, change => -part.RequestResource (resource, -change));
		}
		return store;
	}

	// Drills over the same deposit can be over different cells. The contents are
	// then exactly the same.
	public Store GetDeposit (IBodyResources resources, Cell cell, double quantity)
	{
		return stores.Find (s => s.Name == null && s.Start == quantity && s.Max == double.PositiveInfinity)
			?? AddStore (null, quantity, double.PositiveInfinity, change => -resources.Extract (cell, -change));
	}

	readonly Dictionary<HeatSinkAnimator, Store> cooling = new Dictionary<HeatSinkAnimator, Store> ();

	// Shared by the converters in a part. Cooling cannot be saved for later.
	public Store GetCooling (HeatSinkAnimator heatsink)
	{
		Store store;
		if (!cooling.TryGetValue (heatsink, out store)) {
			store = AddStore (null, 0, 0, null);
			AddProcess ().Add (store, heatsink.GetMaxCooling (), true);
			cooling[heatsink] = store;
		}
		return store;
	}

	// Angles in radians: how far it is past noon at the end, and the time from
	// noon to sunset. The sun moves with the given speed (per second).
	public void SetDaylight (double pastNoon, double halfDay, double speed, double seconds)
	{
		const double circle = 2 * Math.PI;
		if (speed < 0) {
			pastNoon = -pastNoon;
			speed = -speed;
		}
		// for a very long time: fewer but longer days
		speed = Math.Min (speed, circle * MaxDays / seconds);
		double start = pastNoon - speed * seconds;
		// from sunrise
		double angle = (start + halfDay) % circle;
		if (angle < 0) {
			angle += circle;
		}
		sun = angle < 2 * halfDay;
		if (halfDay <= 0 || halfDay >= Math.PI || speed * seconds < 1e-9) {
			return;
		}
		lightTime = 2 * halfDay / speed;
		darkTime = circle / speed - lightTime;
		untilChange = ((sun ? 2 * halfDay : circle) - angle) / speed;
	}

	public void Run (double seconds)
	{
		for (int i = 0; i < MaxJumps && seconds > 0; i++) {
			FindSpeeds ();
			double jump = Math.Min (seconds, untilChange);
			foreach (var store in stores) {
				if (store.Net < 0 && !store.IsEmpty) {
					jump = Math.Min (jump, Math.Max (MinJump, store.Amount / -store.Net));
				} else if (store.Net > 0 && !store.IsFull) {
					jump = Math.Min (jump, Math.Max (MinJump, (store.Max - store.Amount) / store.Net));
				}
			}
			foreach (var store in stores) {
				store.Amount = Math.Max (0, Math.Min (store.Max, store.Amount + store.Net * jump));
			}
			seconds -= jump;
			untilChange -= jump;
			if (untilChange <= 0) {
				sun = !sun;
				untilChange = sun ? lightTime : darkTime;
			}
		}
	}

	void FindSpeeds ()
	{
		foreach (var store in stores) {
			// Those of the last time are a good start. An empty store starts
			// at 0: a drill and a generator that need each other do not start
			// with nothing.
			if (!store.IsEmpty) {
				store.EmptyLimit = 1;
			}
			if (!store.IsFull) {
				store.FullLimit = 1;
			}
		}
		// Each limit depends on the others, so go around until they agree. Smaller
		// steps keep them from chasing each other. If that takes too long, only
		// go down: slower than needed, but never more than there is.
		for (int i = 0; i < 400; i++) {
			double step = i < 100 ? 0.5 : 0.2;
			bool onlyDown = i >= 200;
			double change = 0;
			foreach (var store in stores) {
				if (store.IsEmpty) {
					store.EmptyLimit = Approach (store.EmptyLimit, FindLimit (store, false), step, onlyDown, ref change);
				}
				if (store.IsFull) {
					store.FullLimit = Approach (store.FullLimit, FindLimit (store, true), step, onlyDown, ref change);
				}
			}
			if (change < 1e-9) {
				break;
			}
		}

		foreach (var store in stores) {
			store.Net = 0;
		}
		foreach (var process in processes) {
			process.Speed = process.GetSpeed (sun, null, false);
			foreach (var flow in process.Flows) {
				flow.Store.Net += flow.Rate * process.Speed;
			}
		}
		// in balance: don't let rounding errors look like a change
		foreach (var process in processes) {
			foreach (var flow in process.Flows) {
				if (Math.Abs (flow.Store.Net) < 1e-7 * Math.Abs (flow.Rate)) {
					flow.Store.Net = 0;
				}
			}
		}
	}

	static double Approach (double limit, double target, double step, bool onlyDown, ref double change)
	{
		if (onlyDown) {
			target = Math.Min (limit, target);
			step = 1;
		}
		change = Math.Max (change, Math.Abs (target - limit));
		return limit + (target - limit) * step;
	}

	// The speed at which the users of an empty store use no more than comes in,
	// or the makers of a full one make no more than goes out. Those that are
	// already slower for another reason leave more for the others.
	double FindLimit (Store store, bool full)
	{
		double available = 0;
		foreach (var process in processes) {
			foreach (var flow in process.Flows) {
				if (flow.Store != store) {
					continue;
				}
				if (flow.Rate > 0 != full) {
					available += Math.Abs (flow.Rate) * process.GetSpeed (sun, null, false);
				} else if (flow.Optional) {
					available -= Math.Abs (flow.Rate) * process.GetSpeed (sun, null, false);
				}
			}
		}
		available = Math.Max (0, available);

		double limit = 0;
		while (true) {
			double slower = 0;
			double rates = 0;
			foreach (var process in processes) {
				foreach (var flow in process.Flows) {
					if (flow.Store != store || flow.Optional || flow.Rate > 0 != full) {
						continue;
					}
					double speed = process.GetSpeed (sun, store, full);
					if (speed <= limit) {
						slower += Math.Abs (flow.Rate) * speed;
					} else {
						rates += Math.Abs (flow.Rate);
					}
				}
			}
			if (rates <= 0) {
				return 1;
			}
			double next = Math.Max (0, (available - slower) / rates);
			if (next <= limit * (1 + 1e-12)) {
				return Math.Min (1, next);
			}
			limit = next;
		}
	}

	// Returns the changes by resource
	public Dictionary<string, double> Apply ()
	{
		var changes = new Dictionary<string, double> ();
		foreach (var store in stores) {
			double change = store.Amount - store.Start;
			if (store.Apply == null || change == 0) {
				continue;
			}
			change = store.Apply (change);
			if (store.Name != null) {
				changes[store.Name] = change;
			}
		}
		return changes;
	}
}
}
