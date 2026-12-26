namespace Kethane.Modules.Detector;

/// <summary>
/// A module that shows on the part whether its detector is working.
/// </summary>
public interface IDetectorAnimator
{
    bool IsDetecting { set; }
    float PowerRatio { set; }
}
