using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Utilities;
using KSP.Localization;
using KSP.UI.Screens;
using UnityEngine;

namespace Kethane.Windows.Map
{
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class MapOverlay : MonoBehaviour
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

        // the toolbar button is on; the window itself is only there in map view
        private static bool enable_control_window = false;
        private static bool hide_ui = false;
        private static ApplicationLauncherButton button;
        // only where there is a map to show the overlay on
        private const ApplicationLauncher.AppScenes buttonScenes = ApplicationLauncher.AppScenes.MAPVIEW | ApplicationLauncher.AppScenes.TRACKSTATION;

        private static readonly Color32 colorEmpty = Misc.Parse(SettingsManager.GetValue("ColorEmpty"), new Color32(128, 128, 128, 192));
        private static readonly Color32 colorUnknown = Misc.Parse(SettingsManager.GetValue("ColorUnknown"), new Color32(0, 0, 0, 128));
        private static readonly bool debugEnabled = Misc.Parse(SettingsManager.GetValue("Debug"), false);

        static void button_OnTrue()
        {
            enable_control_window = true;
        }

        static void button_OnFalse()
        {
            enable_control_window = false;
        }

        void onHideUI()
        {
            hide_ui = true;
        }

        void onShowUI ()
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
            var body = MapView.MapCamera != null && MapView.MapCamera.target != null ? getTargetBody(MapView.MapCamera.target) : null;
            var data = KethaneData.Current != null ? KethaneData.Current.GetBodyData(SelectedResource, body) : null;
            if (data == null) { return Texts.Get("Map_NoData"); }

            // 100% only when nothing is left to scan
            var percent = Math.Floor(data.ScannedFraction * 1000) / 10;
            return Texts.Format("Window_Scanned", body.displayName.LocalizeRemoveGender(), percent.ToString("F1"));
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
            GameEvents.onHideUI.Add (onHideUI);
            GameEvents.onShowUI.Add (onShowUI);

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

            MapWindow.Close();
            if (button != null && ApplicationLauncher.Instance != null)
            {
                ApplicationLauncher.Instance.RemoveModApplication(button);
            }
            button = null;

            GameEvents.onGameSceneLoadRequested.Remove(OnGameSceneLoadRequested);
            GameEvents.onGUIApplicationLauncherReady.Remove(OnGUIAppLauncherReady);
            GameEvents.onHideUI.Remove (onHideUI);
            GameEvents.onShowUI.Remove (onShowUI);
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

        // Escape closed the window: switch the button off too
        static void onWindowClosedByGame()
        {
            enable_control_window = false;
            if (button != null) { button.SetFalse(false); }
        }

        private void updateWindow()
        {
            var isMap = (HighLogic.LoadedScene == GameScenes.FLIGHT || HighLogic.LoadedScene == GameScenes.TRACKSTATION)
                && MapView.MapIsEnabled && MapView.MapCamera != null;
            if (enable_control_window && isMap)
            {
                MapWindow.Open(this, onWindowClosedByGame);
                MapWindow.SetVisible(!hide_ui);
                MapWindow.Update();
            }
            else
            {
                MapWindow.Close();
            }
        }

		public void ClearBody ()
		{
			body = null;
		}

        public void Update()
        {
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

            // no tooltip for what is behind a window, or in free camera, where
            // the mouse is hidden in the middle of the screen
            if (CameraMouseLook.MouseLocked || StockUI.IsPointerOver()) { return; }

            var ray = PlanetariumCamera.Camera.ScreenPointToRay(Input.mousePosition);
            hoverCell = Cell.Raycast(ray, KethaneData.GridLevel, bounds, heightAt, gameObject.transform);
        }

        public void RefreshCellColor(Cell cell, CelestialBody body)
        {
            if (body != this.body || resource == null) { return; }
            overlayRenderer.SetCellColor(cell, getCellColor(cell, body, KethaneData.Current));
        }

        private void refreshCellColors()
        {
            if (!HasBody) { return; }
            var data = KethaneData.Current;
            var colors = new CellMap<Color32>(KethaneData.GridLevel, c => getCellColor(c, body, data));
            overlayRenderer.SetCellColors(colors);
        }

        private Color32 getCellColor(Cell cell, CelestialBody body, KethaneData data)
        {
            var bodyResources = data[resource.Resource][body];
            var deposit = bodyResources.Resources.GetQuantity(cell);
            var scanned = bodyResources.IsCellScanned(cell);
            var color = (revealAll ? deposit != null : scanned) ? getDepositColor(resource, bodyResources, deposit) : colorUnknown;
            return color;
        }

		public static Color32 GetCellColor(Cell cell, BodyResourceData bodyResources, ResourceDefinition resource)
		{
            var deposit = bodyResources.Resources.GetQuantity(cell);
            var scanned = bodyResources.IsCellScanned(cell);
            var color = (revealAll ? deposit != null : scanned) ? getDepositColor(resource, bodyResources, deposit) : colorUnknown;
            return color;
		}

        private static Color32 getDepositColor(ResourceDefinition definition, BodyResourceData bodyResources, double? deposit)
        {
            Color32 color;
            if (deposit != null)
            {
                var ratio = (float)(deposit.Value / bodyResources.Resources.MaxQuantity);
                color = (Color32)(definition.ColorFull * ratio + definition.ColorEmpty * (1 - ratio));
            }
            else
            {
                color = colorEmpty;
            }
            return color;
        }

        public void OnGUI()
        {
            if (HighLogic.LoadedScene != GameScenes.FLIGHT && HighLogic.LoadedScene != GameScenes.TRACKSTATION) { return; }

            if (hide_ui || !ShowOverlay || hoverCell == null) { return; }

            if (!MapView.MapIsEnabled || MapView.MapCamera == null || !HasBody) { return; }

            if (skin == null)
            {
                skin = (GUISkin)GameObject.Instantiate(HighLogic.Skin);

                var window = skin.window;
                window.padding = new RectOffset(8, 8, 22, 8);
                window.fontSize = 12;
                skin.window = window;

                var label = skin.label;
                label.margin = new RectOffset(1, 1, 1, 1);
                label.padding = new RectOffset(1, 1, 1, 1);
                label.fontSize = 12;
                label.wordWrap = false;
                skin.label = label;
            }

            GUI.skin = skin;

            var mouse = Event.current.mousePosition;
            var position = new Rect(mouse.x + 16, mouse.y + 4, 180, 32);
            GUILayout.Window(12359, position, mouseWindow, Texts.Get("Map_Title"));
        }

        private void mouseWindow(int windowId)
        {
            var cell = hoverCell.Value;
            var pos = cell.Position;
            var lat = (float)(Math.Atan2(pos.y, Math.Sqrt(pos.x * pos.x + pos.z * pos.z)) * 180 / Math.PI);
            var lon = (float)(Math.Atan2(pos.z, pos.x) * 180 / Math.PI);

            GUILayout.BeginVertical();

            GUILayout.BeginHorizontal();
            GUILayout.Label(Texts.Get("Map_Center"));
            GUILayout.FlexibleSpace();
            GUILayout.Label(String.Format("{0:F1} {1}, {2:F1} {3}", Math.Abs(lat), Texts.Get(lat < 0 ? "Map_South" : "Map_North"), Math.Abs(lon), Texts.Get(lon < 0 ? "Map_West" : "Map_East")));
            GUILayout.EndHorizontal();

            foreach (var definition in KethaneController.ResourceDefinitions)
            {
                GUILayout.BeginHorizontal();

                GUILayout.Label(Texts.Format("Map_Resource", Texts.ResourceName(definition.Resource)));
                GUILayout.FlexibleSpace();
                if (revealAll || KethaneData.Current[definition.Resource][body].IsCellScanned(cell))
                {
                    var deposit = KethaneData.Current[definition.Resource][body].Resources.GetQuantity(cell);
                    GUILayout.Label(deposit != null ? String.Format("{0:N1}", deposit.Value) : Texts.Get("Map_None"));
                }
                else
                {
                    GUILayout.Label(Texts.Get("Map_NoData"));
                }

                GUILayout.EndHorizontal();
            }

            GUILayout.EndVertical();
        }

        // the toggle also calls back when it is only synchronized
        internal void SetRevealAll(bool reveal)
        {
            if (revealAll == reveal) { return; }
            revealAll = reveal;
            refreshCellColors();
        }

        internal void ResetBodyData()
        {
            if (!HasBody) { return; }
            KethaneData.Current[resource.Resource].ResetBodyData(body);
            refreshCellColors();
        }

        internal void ResetGeneratorConfig()
        {
            if (!HasBody) { return; }
            KethaneData.Current.ResetGeneratorConfig(resource);
            refreshCellColors();
        }

        internal static void Export()
        {
            var sb = new StringBuilder();

            var cells = new CellMap<string>(KethaneData.GridLevel);
            foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
            {
                var pos = cell.Position;
                var lat = (float)(Math.Atan2(pos.y, Math.Sqrt(pos.x * pos.x + pos.z * pos.z)) * 180 / Math.PI);
                var lon = (float)(Math.Atan2(pos.z, pos.x) * 180 / Math.PI);
                cells[cell] = String.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},", cell.Index, lat, lon, pos.x, pos.y, pos.z);
            }

            sb.AppendLine("body,resource,cellId,lat,lon,x,y,z,scanned,quantity");

            foreach (var body in FlightGlobals.Bodies)
            {
                foreach (var resource in KethaneController.ResourceDefinitions)
                {
                    foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
                    {
                        var scanned = KethaneData.Current[resource.Resource][body].IsCellScanned(cell);
                        var deposit = KethaneData.Current[resource.Resource][body].Resources.GetQuantity(cell);

                        sb.Append(String.Format("{0},{1},", body.name, resource.Resource));
                        sb.Append(cells[cell]);
                        sb.Append(scanned ? "true" : "false");
                        if ((revealAll || scanned) && deposit != null)
                        {
                            sb.Append(String.Format(CultureInfo.InvariantCulture, ",{0}", deposit.Value));
                        }
                        else
                        {
                            sb.Append(",");
                        }
                        sb.AppendLine();
                    }
                }
            }

            KSP.IO.File.WriteAllText<KethaneController>(sb.ToString(), "kethane_export.csv");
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
}
