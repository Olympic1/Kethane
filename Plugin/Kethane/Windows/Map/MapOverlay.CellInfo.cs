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
    // The window with the contents of the cell under the mouse
    public partial class MapOverlay
    {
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
    }
}
