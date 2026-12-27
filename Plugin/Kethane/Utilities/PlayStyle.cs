namespace Kethane.Utilities;

/// <summary>
/// How much a player has to take care of the fields. The names are in the saved games.
/// </summary>
public enum PlayStyle
{
    // scan, find and drill
    Simple,
    // fields give less when they get empty
    Standard,
    // fields can also die
    Realistic,
}
