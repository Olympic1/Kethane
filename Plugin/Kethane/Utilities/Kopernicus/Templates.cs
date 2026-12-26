using System;
using System.Reflection;

namespace Kethane.Utilities.Kopernicus;

/// <summary>
/// The body that Kopernicus shows in the main menu.
/// </summary>
public class Templates
{
    static Type KopernicusTemplates_class;
    static FieldInfo kop_menuBody;

    public static String MenuBody
    {
        get { return (String)kop_menuBody.GetValue(null); }
    }

    internal static bool Initialize(Assembly kopAsm)
    {
        var types = kopAsm.GetTypes();

        foreach (var t in types)
        {
            if (t.Name == "Templates")
            {
                KopernicusTemplates_class = t;
                kop_menuBody = KopernicusTemplates_class.GetField("MenuBody", BindingFlags.Public | BindingFlags.Static);
                Log.Info($"Kopernicus.Templates `{kop_menuBody}'");
                return true;
            }
        }
        return false;
    }
}
