using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Kethane.Utilities;

/// <summary>
/// Warns when Kethane.dll is not in its own folder.
/// </summary>
[KSPAddon(KSPAddon.Startup.MainMenu, true)]
internal class InstallChecker : MonoBehaviour
{
    protected void Start()
    {
        var assemblies = AssemblyLoader.loadedAssemblies.Where(a => a.assembly.GetName().Name == Assembly.GetExecutingAssembly().GetName().Name).Where(a => a.url != "Kethane/Plugins");
        if (assemblies.Any())
        {
            var badPaths = assemblies.Select(a => a.path).Select(p => Uri.UnescapeDataString(new Uri(Path.GetFullPath(KSPUtil.ApplicationRootPath)).MakeRelativeUri(new Uri(p)).ToString().Replace('/', Path.DirectorySeparatorChar)));
            PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), "InstallChecker", Texts.Get("Install_Title"), Texts.Format("Install_Text", String.Join("\n", badPaths.ToArray())), Texts.Get("Install_OK"), false, HighLogic.UISkin);
        }
    }
}
