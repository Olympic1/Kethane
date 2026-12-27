using System.Collections.Generic;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using KSP.Localization;

namespace Kethane.Utilities;

/// <summary>
/// The texts of the plugin, from GameData/Kethane/Localization. Attributes (KSPField, KSPEvent and KSPAction) use
/// the full tag: KSP translates those.
/// </summary>
internal static class Texts
{
    private const string Prefix = "#autoLOC_Kethane_";

    // some texts are asked for in every frame
    private static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

    static Texts()
    {
        GameEvents.onLanguageSwitched.Add(cache.Clear);
    }

    public static string Get(string name)
    {
        string text;
        if (!cache.TryGetValue(name, out text))
        {
            text = Localizer.Format(Prefix + name);
            cache[name] = text;
        }
        return text;
    }

    public static string Format(string name, params string[] arguments)
    {
        return Localizer.Format(Prefix + name, arguments);
    }

    // with its kind, if it has one
    public static string FieldName(IFieldResources fields, KethaneField field)
    {
        var type = fields.GetTypeTitle(field);
        return type != null ? Format("Map_Field", field.Name, type) : field.Name;
    }

    // with how full it is; only that in the simple play style
    public static string FieldHealth(KethaneField field)
    {
        if (field.IsDead) { return Get("Health_Dead"); }
        var fill = field.Fill.ToString("P0");
        return KethaneParameters.CurrentStyle == PlayStyle.Simple ? fill : Format("Map_Health", Get("Health_" + field.Health), fill);
    }

    // the name for the player, instead of the internal one
    public static string ResourceName(string resource)
    {
        var definition = resource != null ? PartResourceLibrary.Instance.GetDefinition(resource) : null;
        return definition != null ? definition.displayName.LocalizeRemoveGender() : resource;
    }
}
