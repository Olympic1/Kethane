using System.Collections.Generic;
using System.Linq;
using Kethane.Modules.Detector;
using Kethane.Utilities;

namespace Kethane.Vessels.Scanning;

/// <summary>
/// What the scanner has to know about a detector, also while its vessel is not loaded.
/// </summary>
public class KethaneProtoDetector
{
    public float DetectingPeriod;
    public float DetectingHeight;
    public float PowerConsumption;
    public float FieldOfView;
    public List<string> resources;
    KethaneVesselScanner vesselScanner;
    bool isDetecting;
    public bool IsDetecting
    {
        get
        {
            return isDetecting;
        }
        set
        {
            isDetecting = value;
            vesselScanner.UpdateDetecting();
        }
    }
    public double TimerEcho;
    public double powerRatio;

    public KethaneProtoDetector(KethaneDetector det,
                                 KethaneVesselScanner scanner)
    {
        vesselScanner = scanner;
        DetectingPeriod = det.DetectingPeriod;
        DetectingHeight = det.DetectingHeight;
        PowerConsumption = det.PowerConsumption;
        FieldOfView = det.FieldOfView;
        resources = det.resources;
        IsDetecting = det.IsDetecting;
        TimerEcho = 0;
    }

    public KethaneProtoDetector(ConfigNode node,
                                 KethaneVesselScanner scanner)
    {
        vesselScanner = scanner;
        DetectingPeriod = Misc.Parse(node.GetValue("DetectingPeriod"), 0f);
        DetectingHeight = Misc.Parse(node.GetValue("DetectingHeight"), 0f);
        PowerConsumption = Misc.Parse(node.GetValue("PowerConsumption"), 0f);
        TimerEcho = Misc.Parse(node.GetValue("TimerEcho"), 0.0);
        IsDetecting = Misc.Parse(node.GetValue("IsDetecting"), false);
        resources = node.GetNodes("Resource").Select(n => n.GetValue("Name")).ToList();
    }

    public void Save(ConfigNode node)
    {
        var n = node.AddNode("Detector");
        n.AddValue("DetectingPeriod", DetectingPeriod);
        n.AddValue("DetectingHeight", DetectingHeight);
        n.AddValue("PowerConsumption", PowerConsumption);
        n.AddValue("IsDetecting", IsDetecting);
        n.AddValue("TimerEcho", TimerEcho);
        foreach (var res in resources)
        {
            var resnode = n.AddNode("Resource");
            resnode.AddValue("Name", res);
        }
    }
}
