using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Modules.Detector;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Vessels.Scanning;

/// <summary>
/// Scans with the detectors of a vessel, also when it is not loaded. That is why it takes the power from the
/// batteries itself.
/// </summary>
public partial class KethaneVesselScanner : VesselModule
{
    List<KethaneDetector> detectors;
    List<KethaneProtoDetector> protoDetectors;
    List<IKethaneBattery> batteryList = new List<IKethaneBattery>();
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
    readonly List<Cell> cells = new List<Cell>();

    const string ElectricCharge = "ElectricCharge";

    void FindDetectors()
    {
        detectors = vessel.FindPartModulesImplementing<KethaneDetector>();
        protoDetectors = new List<KethaneProtoDetector>();
        foreach (var det in detectors)
        {
            det.scanner = new KethaneProtoDetector(det, this);
            protoDetectors.Add(det.scanner);
        }
    }

    // The field of view is a property of the part and not saved with the vessel,
    // so that vessels from older versions have it too.
    void FindFieldsOfView()
    {
        if (protoDetectors == null)
        {
            return;
        }
        var views = new List<float>();
        foreach (var p in vessel.protoVessel.protoPartSnapshots)
        {
            var prefab = p.partInfo != null ? p.partInfo.partPrefab : null;
            if (prefab == null)
            {
                continue;
            }
            foreach (var detector in prefab.Modules.OfType<KethaneDetector>())
            {
                views.Add(detector.FieldOfView);
            }
        }
        // the detectors are saved in the order of the parts
        for (int i = 0; i < protoDetectors.Count && views.Count == protoDetectors.Count; i++)
        {
            protoDetectors[i].FieldOfView = views[i];
        }
    }

    public void UpdateDetecting()
    {
        // FixedUpdate will set to the correct value, but need to ensure
        // FixedUpdate gets run at least once.
        isScanning = true;
    }

    public override bool ShouldBeActive()
    {
        bool active = base.ShouldBeActive();
        active &= (!started || isScanning);
        return active;
    }

    void onVesselCreate(Vessel v)
    {
        if (v == vessel)
        {
            GameEvents.onVesselCreate.Remove(onVesselCreate);
            FindBatteries();
        }
    }

    protected override void OnLoad(ConfigNode node)
    {
        protoDetectors = new List<KethaneProtoDetector>();
        for (int i = 0; i < node.nodes.Count; i++)
        {
            ConfigNode n = node.nodes[i];
            if (n.name == "Detector")
            {
                var det = new KethaneProtoDetector(n, this);
                protoDetectors.Add(det);
            }
        }
        generatorEC = Misc.Parse(node.GetValue("generatorEC"), 0.0);

        GameEvents.onVesselCreate.Remove(onVesselCreate);
        GameEvents.onVesselCreate.Add(onVesselCreate);

        // ensure the scanner runs at least once when the vessel is not loaded
        isScanning = true;
    }

    protected override void OnSave(ConfigNode node)
    {
        if (protoDetectors == null)
        {
            return;
        }
        if (vessel.loaded)
        {
            // need to find out what generators are available before saving,
            // but only when loaded as unloaded vessels already have
            // generatorEC set.
            FindGenerators();
        }
        node.AddValue("generatorEC", generatorEC);
        for (int i = 0; i < protoDetectors.Count; i++)
        {
            protoDetectors[i].Save(node);
        }
    }

    void onVesselWasModified(Vessel v)
    {
        // an unloaded vessel has no parts to look at, only what was saved
        if (v == vessel && v.loaded)
        {
            FindDetectors();
            FindBatteries();
        }
    }

    protected override void OnAwake()
    {
        GameEvents.onVesselWasModified.Add(onVesselWasModified);
        planetLayerMask = 1 << LayerMask.NameToLayer("Scaled Scenery");
    }

    void OnDestroy()
    {
        GameEvents.onVesselWasModified.Remove(onVesselWasModified);
        GameEvents.onVesselCreate.Remove(onVesselCreate);
    }

    bool ValidVesselType(VesselType type)
    {
        switch (type)
        {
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

    protected override void OnStart()
    {
        started = true;

        if (!ValidVesselType(vessel.vesselType))
        {
            vessel.vesselModules.Remove(this);
            Destroy(this);
            return;
        }

        PingEmpty = CreatePing("Kethane/Sounds/echo_empty");
        PingDeposit = CreatePing("Kethane/Sounds/echo_deposit");
    }

    // On an object of its own: the vessel's object is also its root part's, and
    // Part.Start sets the first AudioSource it finds there to loop.
    AudioSource CreatePing(string url)
    {
        var pingObject = new GameObject("KethanePing");
        pingObject.transform.SetParent(transform, false);
        var ping = pingObject.AddComponent<AudioSource>();
        ping.clip = GameDatabase.Instance.GetAudioClip(url);
        ping.playOnAwake = false;
        ping.loop = false;
        return ping;
    }

    public override void OnLoadVessel()
    {
        FindDetectors();
        FindBatteries();
    }

    public override void OnUnloadVessel()
    {
        FindGenerators();
    }

    void FixedUpdate()
    {
        if (protoDetectors == null)
        {
            return;
        }

        // The parts are gone once the vessel unloads, and KSP only makes the
        // saved version after OnUnloadVessel.
        if (batterySource != (vessel.loaded ? null : vessel.protoVessel))
        {
            FindBatteries();
        }

        double Altitude = vessel.getTrueAltitude();
        var detected = false;
        var ping = false;
        isScanning = false;
        for (int i = protoDetectors.Count; i-- > 0;)
        {
            var detector = protoDetectors[i];
            if (!detector.IsDetecting)
            {
                continue;
            }
            isScanning = true;
            if (Altitude < detector.DetectingHeight)
            {
                double req = detector.PowerConsumption * TimeWarp.fixedDeltaTime;
                double drawn = DrawEC(req);
                detector.powerRatio = req > 0 ? drawn / req : 1;

                detector.TimerEcho += TimeWarp.fixedDeltaTime * detector.powerRatio;
                var TimerThreshold = detector.DetectingPeriod * (1 + Altitude * 2e-6);
                if (detector.TimerEcho >= TimerThreshold && KethaneData.Current != null)
                {
                    // the seconds with power since the last scan
                    Scan(detector, Altitude, detector.TimerEcho, ref ping, ref detected);
                    detector.TimerEcho = 0;
                }
            }
        }
        if (ping && KethaneDetector.ScanningSound
            && vessel == FlightGlobals.ActiveVessel)
        {
            (detected ? PingDeposit : PingEmpty).Play();
        }

        // when the vessel is loaded, let KSP deal with power generation
        if (!vessel.loaded)
        {
            RunGenerators();
            if (solarEC > 0)
            {
                RunSolarPanels();
            }
        }
    }
}
