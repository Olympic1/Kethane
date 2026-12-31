using System;
using System.Collections.Generic;
using System.Linq;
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

    // what it holds, and what it holds when it is full; an estimate as long as it is not tested
    public static string FieldAmount(KethaneField field)
    {
        if (!field.IsKnown)
        {
            double low, high;
            field.GetEstimate(field.Quantity, out low, out high);
            return Format("Map_Estimate", low.ToString("N0"), high.ToString("N0"));
        }
        return Format("Map_Amount", field.Quantity.ToString("N0"), field.InitialQuantity.ToString("N0"));
    }

    // When it is better, null if that is not known: it does not grow, or a drill is working in it.
    public static string FieldRecovery(KethaneField field)
    {
        if (field.IsDrilled) { return null; }
        double seconds;
        string text;
        if (KethaneParameters.CurrentStyle == PlayStyle.Simple)
        {
            // it never gets there completely
            const double full = 0.99;
            seconds = field.GetTimeUntil(full);
            text = Get("Map_Full");
        }
        else
        {
            FieldHealth health;
            double fill;
            if (!field.GetNextHealth(out health, out fill)) { return null; }
            seconds = field.GetTimeUntil(fill);
            text = Get("Health_" + health);
        }
        return seconds > 0 && !double.IsInfinity(seconds) ? Format("Map_Recovery", text, Duration(seconds)) : null;
    }

    // with the two largest units, such as days and hours, and at least a minute (or a second)
    public static string Duration(double seconds, bool withSeconds = false)
    {
        // only KSP 1.12 can leave out the others itself
        const string separator = ", ";
        var units = KSPUtil.PrintDateDeltaCompact(Math.Max(withSeconds ? 1 : 60, seconds), true, withSeconds).Split(new[] { separator }, StringSplitOptions.None);
        return String.Join(separator, units.Take(2).ToArray());
    }

    // for the middle of a sentence: KSP writes "The Mun"
    public static string BodyInText(CelestialBody body)
    {
        const string article = "The ";
        var name = body.displayName.LocalizeRemoveGender();
        return name.StartsWith(article, StringComparison.Ordinal) ? "the " + name.Substring(article.Length) : name;
    }

    // the name for the player, instead of the internal one
    public static string ResourceName(string resource)
    {
        var definition = resource != null ? PartResourceLibrary.Instance.GetDefinition(resource) : null;
        return definition != null ? definition.displayName.LocalizeRemoveGender() : resource;
    }
}
