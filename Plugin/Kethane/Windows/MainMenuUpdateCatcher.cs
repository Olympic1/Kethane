using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Windows;

/// <summary>
/// Follows Kopernicus when that shows another body in the main menu.
/// </summary>
[KSPAddon(KSPAddon.Startup.Instantly, true)]
internal class MainMenuUpdateCatcher : MonoBehaviour
{
    public static GameObject MenuBody = null;
    public static bool updated = false;

    protected void Start()
    {
        if (Utilities.Kopernicus.KopernicusWrapper.Initialize())
        {
            Utilities.Kopernicus.Events.OnRuntimeUtilityUpdateMenu.Add(UpdateMenu);
        }
        GameObject.DontDestroyOnLoad(this);
    }

    void OnDestroy()
    {
        if (Utilities.Kopernicus.KopernicusWrapper.Initialize())
        {
            Utilities.Kopernicus.Events.OnRuntimeUtilityUpdateMenu.Remove(UpdateMenu);
        }
    }

    void UpdateMenu()
    {
        // if we're in here, Kopernicus is known to have set up a main menu body and thus various safety checks have already been done
        MainMenu main = FindObjectOfType<MainMenu>();
        MainMenuEnvLogic logic = main.envLogic;
        GameObject space = logic.areas[1];
        string menuBody = Utilities.Kopernicus.Templates.MenuBody;
        foreach (Transform t in space.transform)
        {
            if (t.gameObject.activeInHierarchy && t.name == menuBody)
            {
                Log.Info($"UpdateMenu: {t.name}");
                MenuBody = t.gameObject;
            }
        }
        updated = true;
    }
}
