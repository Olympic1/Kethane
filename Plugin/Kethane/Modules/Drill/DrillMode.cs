using System;
using Kethane.Deposits;

namespace Kethane.Modules.Drill;

/// <summary>
/// How hard a drill works. The names are in the saved games.
/// </summary>
public enum DrillMode
{
    Careful,
    Normal,
    Maximum,
}

/// <summary>
/// What the modes of a drill mean.
/// </summary>
internal static class DrillModes
{
    // compared with the speed and the power in the part config
    public static double GetSpeed(this DrillMode mode)
    {
        return mode == DrillMode.Careful ? 0.6 : mode == DrillMode.Maximum ? 1.3 : 1;
    }

    public static double GetPower(this DrillMode mode)
    {
        return mode == DrillMode.Careful ? 0.5 : mode == DrillMode.Maximum ? 2 : 1;
    }

    // How full a field stays: from there on, a drill only takes what grows back.
    public static double GetMinFill(this DrillMode mode)
    {
        return mode == DrillMode.Careful ? 0.5 : mode == DrillMode.Maximum ? 0 : KethaneField.DormantFill;
    }

    public static DrillMode Parse(string text)
    {
        DrillMode mode;
        return Enum.TryParse(text, out mode) ? mode : DrillMode.Normal;
    }
}
