using System;
using Kethane.Deposits;
using Kethane.Utilities;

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
    // while the player is away a field never dies
    private const double awayFill = 0.05;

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
        return KethaneParameters.CurrentStyle == PlayStyle.Simple || mode == DrillMode.Maximum ? 0
            : mode == DrillMode.Careful ? 0.5 : KethaneField.DormantFill;
    }

    public static double GetMinFillAway(this DrillMode mode)
    {
        return CanKill(mode) ? awayFill : GetMinFill(mode);
    }

    public static bool CanKill(this DrillMode mode)
    {
        return mode == DrillMode.Maximum && KethaneParameters.CurrentStyle == PlayStyle.Realistic;
    }

    // no choice in the simple play style
    public static DrillMode Parse(string text)
    {
        DrillMode mode;
        return KethaneParameters.CurrentStyle != PlayStyle.Simple && Enum.TryParse(text, out mode) ? mode : DrillMode.Normal;
    }
}
