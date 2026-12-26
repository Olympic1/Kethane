using System;
using System.IO;
using UnityEngine;

namespace Kethane.Utilities;

/// <summary>
/// Copies the tutorial to where KSP looks for it.
/// </summary>
[KSPAddon(KSPAddon.Startup.Instantly, true)]
internal class TutorialInstaller : MonoBehaviour
{
    public void Start()
    {
        var sourcePath = Path.GetFullPath(KSPUtil.ApplicationRootPath) + "GameData/Kethane/Tutorials/";
        var sourceUri = new Uri(sourcePath);
        var destinationUri = new Uri(Path.GetFullPath(KSPUtil.ApplicationRootPath) + "saves/training/");

        if (!Directory.Exists(sourcePath)) { return; }

        foreach (var file in new DirectoryInfo(sourcePath).GetFiles("*", SearchOption.AllDirectories))
        {
            var destination = new Uri(destinationUri, sourceUri.MakeRelativeUri(new Uri(file.FullName))).LocalPath;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                file.CopyTo(destination, true);
            }
            catch (Exception e)
            {
                Log.Warning(String.Format("Could not install tutorial file {0}: {1}", file.Name, e.Message));
            }
        }
    }
}
