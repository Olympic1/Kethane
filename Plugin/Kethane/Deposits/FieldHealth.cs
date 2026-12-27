namespace Kethane.Deposits;

/// <summary>
/// How a field is doing. This follows from how full it is.
/// </summary>
public enum FieldHealth
{
    Flourishing,
    Stable,
    Stressed,
    Dormant,
    // only in the realistic play style
    Dead,
}
