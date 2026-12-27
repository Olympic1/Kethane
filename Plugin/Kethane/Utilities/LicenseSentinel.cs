using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Kethane.Utilities;

/// <summary>
/// Puts the license, which is inside the plugin, next to it.
/// </summary>
[KSPAddon(KSPAddon.Startup.Instantly, true)]
internal class LicenseSentinel : MonoBehaviour
{
    protected void Start()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var path = assembly.Location;
        if (!Path.GetFileName(path).Equals("Kethane.dll", StringComparison.OrdinalIgnoreCase))
        {
            path += "-Kethane";
        }
        else
        {
            path = Path.ChangeExtension(path, null);
        }
        using (var reader = new StreamReader(assembly.GetManifestResourceStream("Kethane.Kethane-LICENSE.txt")))
        {
            File.WriteAllText(path + "-LICENSE.txt", reader.ReadToEnd());
        }
    }
}
