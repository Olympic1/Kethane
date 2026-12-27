namespace Kethane.Vessels.Scanning;

/// <summary>
/// Something with electric charge, on a vessel that is loaded or not.
/// </summary>
public interface IKethaneBattery
{
    double amount { get; set; }

    // no plan on setting at this stage
    double maxAmount { get; /*set;*/ }

    // no plan on setting at this stage
    bool flowState { get; /*set;*/ }
}
