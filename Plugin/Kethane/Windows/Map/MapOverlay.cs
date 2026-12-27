using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Utilities;
using KSP.UI.Screens;
using UnityEngine;

namespace Kethane.Windows.Map;

/// <summary>
/// The hexagons on the map, with the toolbar button and the player's choices.
/// </summary>
[KSPAddon(KSPAddon.Startup.MainMenu, true)]
public partial class MapOverlay : MonoBehaviour
{
    public static MapOverlay Instance { get; private set; }
    public static string SelectedResource { get; set; }
    public static bool ShowOverlay { get; set; }

    private CelestialBody body;
    private Dictionary<CelestialBody, double> bodyRadii = new Dictionary<CelestialBody, double>();
    private GUISkin skin;
    private Cell? hoverCell;
    private ResourceDefinition resource;
    private Func<Cell, float> heightAt;
    private BoundsMap bounds;
    private OverlayRenderer overlayRenderer;

    private static bool revealAll = false;

    // the toolbar button is on: in the map for the window, in the Space Center for the logbook
    private static bool enable_control_window = false;
    private static bool hide_ui = false;
    private static ApplicationLauncherButton button;
    // where there is a map to show the overlay on, and in the Space Center to read the logbook
    private const ApplicationLauncher.AppScenes buttonScenes = ApplicationLauncher.AppScenes.SPACECENTER | ApplicationLauncher.AppScenes.MAPVIEW | ApplicationLauncher.AppScenes.TRACKSTATION;

    private static readonly Color32 colorEmpty = Misc.Parse(SettingsManager.GetValue("ColorEmpty"), new Color32(128, 128, 128, 192));
    private static readonly Color32 colorDead = Misc.Parse(SettingsManager.GetValue("ColorDead"), new Color32(56, 52, 48, 224));
    private static readonly Color32 colorUnknown = Misc.Parse(SettingsManager.GetValue("ColorUnknown"), new Color32(0, 0, 0, 128));
    private static readonly bool debugEnabled = Misc.Parse(SettingsManager.GetValue("Debug"), false);

    static void button_OnTrue()
    {
        enable_control_window = true;
        if (HighLogic.LoadedScene == GameScenes.SPACECENTER) { LogbookWindow.Open(); }
    }

    static void button_OnFalse()
    {
        enable_control_window = false;
    }

    void onHideUI()
    {
        hide_ui = true;
    }

    void onShowUI()
    {
        hide_ui = false;
    }

    // Set when a detector (and not the player) switched the overlay on.
    private static bool shownByScan = false;

    static MapOverlay()
    {
        // Like the stock resource map, the overlay always starts hidden.
        SelectedResource = "Kethane";
    }

    // Show the overlay when a detector is activated
    internal static bool AutoShow
    {
        get { return Misc.Parse(SettingsManager.GetValue("ShowMapWhenScanning"), true); }
        set
        {
            // the toggle also calls back when it is only synchronized
            if (AutoShow != value) { SettingsManager.SetValue("ShowMapWhenScanning", value); }
        }
    }

    internal static bool DebugEnabled { get { return debugEnabled; } }
    internal static bool RevealAll { get { return revealAll; } }
    internal static int ResourceCount { get { return KethaneController.ResourceDefinitions.Count(); } }

    // needs a body and a resource, which are only there once the overlay was shown
    internal bool HasBody { get { return body != null && resource != null && resource.Resource == SelectedResource && KethaneData.Current != null; } }
    internal string BodyName { get { return body != null ? body.displayName.LocalizeRemoveGender() : Texts.Get("Map_None"); } }

    // for the window: how much of the body in the map has been scanned, also
    // when the overlay is hidden
    internal static string GetScanProgress()
    {
        var body = GetMapBody();
        var data = KethaneData.Current != null ? KethaneData.Current.GetBodyData(SelectedResource, body) : null;
        if (data == null) { return Texts.Get("Map_NoData"); }

        // 100% only when nothing is left to scan
        var percent = Math.Floor(data.ScannedFraction * 1000) / 10;
        return Texts.Format("Window_Scanned", body.displayName.LocalizeRemoveGender(), percent.ToString("F1"));
    }

    internal static CelestialBody GetMapBody()
    {
        return MapView.MapCamera != null && MapView.MapCamera.target != null ? getTargetBody(MapView.MapCamera.target) : null;
    }

    internal static void SelectNextResource(int step)
    {
        var defs = KethaneController.ResourceDefinitions.Select(d => d.Resource).ToList();
        if (defs.Count == 0) { return; }
        var index = Math.Max(0, defs.IndexOf(SelectedResource));
        SelectedResource = defs[(index + step + defs.Count) % defs.Count];
    }

    // The player switched a detector of the active vessel on or off.
    // The overlay follows, unless the player had already opened it.
    internal static void OnScanningChanged(bool scanning)
    {
        if (scanning)
        {
            if (AutoShow && !ShowOverlay)
            {
                ShowOverlay = true;
                shownByScan = true;
            }
        }
        else if (shownByScan)
        {
            ShowOverlay = false;
            shownByScan = false;
        }
    }

    public static Cell GetCellUnder(CelestialBody body, Vector3 worldPosition)
    {
        return Cell.Containing(body.transform.InverseTransformPoint(worldPosition), KethaneData.GridLevel);
    }

    public static Cell GetCellUnder(CelestialBody body, double latitude, double longitude)
    {
        return Cell.Containing(body.GetRelSurfaceNVector(latitude, longitude), KethaneData.GridLevel);
    }

    public void Awake()
    {
        enabled = true;
    }

    public void Start()
    {
        GameObject.DontDestroyOnLoad(this);

        GameEvents.onGUIApplicationLauncherReady.Add(OnGUIAppLauncherReady);
        GameEvents.onGameSceneLoadRequested.Add(OnGameSceneLoadRequested);
        if (ApplicationLauncher.Ready) { OnGUIAppLauncherReady(); }
        GameEvents.onHideUI.Add(onHideUI);
        GameEvents.onShowUI.Add(onShowUI);
        addFacilityEvents();

        Instance = this;

        overlayRenderer = gameObject.AddComponent<OverlayRenderer>();
        overlayRenderer.SetGridLevel(KethaneData.GridLevel);

        var node = ConfigNode.Load(KSPUtil.ApplicationRootPath + "GameData/Kethane/Grid.cfg");
        if (node == null) { return; }
        foreach (var body in FlightGlobals.Bodies)
        {
            var radius = Misc.Parse(node.GetValue(body.name), 0.0);
            if (radius > 0) { bodyRadii[body] = radius; }
        }
    }

    public void OnDestroy()
    {
        SettingsManager.Save();

        LogbookWindow.Close();
        FieldsWindow.Close();
        MapWindow.Close();
        if (button != null && ApplicationLauncher.Instance != null)
        {
            ApplicationLauncher.Instance.RemoveModApplication(button);
        }
        button = null;

        GameEvents.onGameSceneLoadRequested.Remove(OnGameSceneLoadRequested);
        GameEvents.onGUIApplicationLauncherReady.Remove(OnGUIAppLauncherReady);
        GameEvents.onHideUI.Remove(onHideUI);
        GameEvents.onShowUI.Remove(onShowUI);
        removeFacilityEvents();
        Instance = null;
    }

    void OnGUIAppLauncherReady()
    {
        if (!ApplicationLauncher.Ready) { return; }
        if (button == null)
        {
            var tex = GameDatabase.Instance.GetTexture("Kethane/toolbar", false);
            button = ApplicationLauncher.Instance.AddModApplication(button_OnTrue, button_OnFalse, null, null, null, null, buttonScenes, tex);
        }
        else
        {
            // When the toolbar moves between the top and the bottom of the
            // screen (main menu to space center, for example), KSP rebuilds
            // it and shows every button again, also the hidden ones, while
            // it still thinks they are hidden. Show it officially first,
            // so that hiding it really does something.
            button.VisibleInScenes = ApplicationLauncher.AppScenes.ALWAYS;
            button.VisibleInScenes = buttonScenes;
        }
    }

    // Every scene starts with the window closed and the button off.
    void OnGameSceneLoadRequested(GameScenes scene)
    {
        LogbookWindow.Close();
        FieldsWindow.Close();
        MapWindow.Close();
        enable_control_window = false;
        if (button != null) { button.SetFalse(false); }
        hoverCell = null;
        if (scene == GameScenes.MAINMENU)
        {
            ShowOverlay = false;
            shownByScan = false;
            revealAll = false;
        }
    }

    // Escape closed the window, or something else takes its place. The next update closes what is still open.
    void switchOff()
    {
        enable_control_window = false;
        if (button != null) { button.SetFalse(false); }
    }

    // The buildings of the Space Center that open in the same scene. KSP hides the toolbar there.
    private void addFacilityEvents()
    {
        GameEvents.onGUIAdministrationFacilitySpawn.Add(switchOff);
        GameEvents.onGUIAstronautComplexSpawn.Add(switchOff);
        GameEvents.onGUIMissionControlSpawn.Add(switchOff);
        GameEvents.onGUIRnDComplexSpawn.Add(switchOff);
        GameEvents.onGUILaunchScreenSpawn.Add(onLaunchScreenSpawn);
    }

    private void removeFacilityEvents()
    {
        GameEvents.onGUIAdministrationFacilitySpawn.Remove(switchOff);
        GameEvents.onGUIAstronautComplexSpawn.Remove(switchOff);
        GameEvents.onGUIMissionControlSpawn.Remove(switchOff);
        GameEvents.onGUIRnDComplexSpawn.Remove(switchOff);
        GameEvents.onGUILaunchScreenSpawn.Remove(onLaunchScreenSpawn);
    }

    void onLaunchScreenSpawn(GameEvents.VesselSpawnInfo info)
    {
        switchOff();
    }

    private void updateWindow()
    {
        var isMap = (HighLogic.LoadedScene == GameScenes.FLIGHT || HighLogic.LoadedScene == GameScenes.TRACKSTATION)
            && MapView.MapIsEnabled && MapView.MapCamera != null;
        if (enable_control_window && isMap)
        {
            MapWindow.Open(this, switchOff);
            MapWindow.SetVisible(!hide_ui);
            MapWindow.Update();
            LogbookWindow.Update(!hide_ui);
            FieldsWindow.Update(!hide_ui);
            return;
        }

        FieldsWindow.Close();
        MapWindow.Close();
        if (enable_control_window && HighLogic.LoadedScene == GameScenes.SPACECENTER)
        {
            LogbookWindow.Update(!hide_ui);
            // closed by the player: switch the button off too
            if (!LogbookWindow.IsOpen) { switchOff(); }
        }
        else
        {
            LogbookWindow.Close();
        }
    }

    public void ClearBody()
    {
        body = null;
    }

    public void Update()
    {
        ButtonLight.Update(button, LogbookWindow.HasNewPages());
        updateWindow();
        hoverCell = null;

        // switched off by hand: the next scan may show it again
        if (!ShowOverlay) { shownByScan = false; }

        if (HighLogic.LoadedScene != GameScenes.FLIGHT && HighLogic.LoadedScene != GameScenes.TRACKSTATION)
        {
            overlayRenderer.IsVisible = false;
            return;
        }

        if (!MapView.MapIsEnabled || !ShowOverlay || MapView.MapCamera == null || KethaneData.Current == null)
        {
            overlayRenderer.IsVisible = false;
            return;
        }

        // deposits may have changed (drilling, replenishing) while it was hidden
        var justShown = !overlayRenderer.IsVisible;
        overlayRenderer.IsVisible = true;

        var target = MapView.MapCamera.target;

        var newBody = getTargetBody(target);
        var bodyChanged = (newBody != null) && (newBody != body);
        if (bodyChanged)
        {
            body = newBody;

            heightAt = getHeightRatioMap();
            bounds = new BoundsMap(heightAt, KethaneData.GridLevel);

            overlayRenderer.SetHeightMap(heightAt);

            var radius = bodyRadii.ContainsKey(body) ? bodyRadii[body] : 1.025;
            overlayRenderer.SetRadiusMultiplier((float)radius);
            overlayRenderer.SetTarget(body.MapObject.transform);
        }

        if (bodyChanged || resource == null || resource.Resource != SelectedResource)
        {
            // fall back to the first resource if the selected one is not
            // defined (e.g. Kethane itself was patched out)
            var definitions = KethaneController.ResourceDefinitions;
            resource = definitions.FirstOrDefault(r => r.Resource == SelectedResource) ?? definitions.FirstOrDefault();
            if (resource == null)
            {
                overlayRenderer.IsVisible = false;
                return;
            }
            SelectedResource = resource.Resource;
            refreshCellColors();
        }
        else if (justShown)
        {
            refreshCellColors();
        }
        updateFieldColors();
        updateHighlight();

        // no tooltip for what is behind a window, or in free camera, where
        // the mouse is hidden in the middle of the screen
        if (CameraMouseLook.MouseLocked || StockUI.IsPointerOver()) { return; }

        var ray = PlanetariumCamera.Camera.ScreenPointToRay(Input.mousePosition);
        hoverCell = Cell.Raycast(ray, KethaneData.GridLevel, bounds, heightAt, gameObject.transform);
    }

    private static CelestialBody getTargetBody(MapObject target)
    {
        if (target.type == MapObject.ObjectType.CelestialBody)
        {
            return target.celestialBody;
        }
        else if (target.type == MapObject.ObjectType.ManeuverNode)
        {
            return target.maneuverNode.patch.referenceBody;
        }
        else if (target.type == MapObject.ObjectType.Vessel)
        {
            return target.vessel.mainBody;
        }

        return null;
    }

    private Func<Cell, float> getHeightRatioMap()
    {
        Func<Cell, float> heightRatioAt;

        try
        {
            var bodyTerrain = TerrainData.ForBody(body);
            heightRatioAt = c => Math.Max(1, bodyTerrain.GetHeightRatio(c));
        }
        catch (ArgumentException)
        {
            heightRatioAt = c => 1;
        }

        return heightRatioAt;
    }
}
