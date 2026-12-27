using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace Kethane.Utilities;

/// <summary>
/// The settings of a game, in the stock difficulty settings. The name of this class is in the saved games: keep it,
/// or the settings are lost.
/// </summary>
public class KethaneParameters : GameParameters.CustomParameterNode
{
    private static readonly PlayStyle[] styles = { PlayStyle.Simple, PlayStyle.Standard, PlayStyle.Realistic };

    // not public: KSP would save it as well
    internal PlayStyle Style = PlayStyle.Standard;

    // KSP shows this one: it would not translate the values of the enum
    [GameParameters.CustomParameterUI("#autoLOC_Kethane_Settings_Style", toolTip = "#autoLOC_Kethane_Settings_Style_Info", autoPersistance = false)]
    public string StyleName
    {
        get { return getName(Style); }
        set { Style = styles.FirstOrDefault(s => getName(s) == value); }
    }

    [GameParameters.CustomParameterUI("#autoLOC_Kethane_Settings_Messages", toolTip = "#autoLOC_Kethane_Settings_Messages_Info", autoPersistance = false)]
    public bool LogbookMessages = true;

    public static PlayStyle CurrentStyle
    {
        get { return current != null ? current.Style : PlayStyle.Standard; }
    }

    public static bool HasLogbookMessages
    {
        get { return current == null || current.LogbookMessages; }
    }

    private static KethaneParameters current
    {
        get
        {
            var game = HighLogic.CurrentGame;
            return game != null && game.Parameters != null ? game.Parameters.CustomParams<KethaneParameters>() : null;
        }
    }

    public override string Title { get { return Texts.Get("Settings_Title"); } }
    public override string Section { get { return "Kethane"; } }
    public override string DisplaySection { get { return Texts.Get("Window_Title"); } }
    public override int SectionOrder { get { return 1; } }
    public override GameParameters.GameMode GameMode { get { return GameParameters.GameMode.ANY; } }
    // the same for all difficulties
    public override bool HasPresets { get { return false; } }

    public override IList ValidValues(MemberInfo member)
    {
        return member.Name == "StyleName" ? styles.Select(getName).ToList() : null;
    }

    public override void OnLoad(ConfigNode node)
    {
        PlayStyle style;
        Style = Enum.TryParse(node.GetValue("Style"), out style) ? style : PlayStyle.Standard;
        LogbookMessages = Misc.Parse(node.GetValue("LogbookMessages"), true);
    }

    public override void OnSave(ConfigNode node)
    {
        node.AddValue("Style", Style.ToString());
        node.AddValue("LogbookMessages", LogbookMessages);
    }

    private static string getName(PlayStyle style)
    {
        return Texts.Get("Settings_Style_" + style);
    }
}
