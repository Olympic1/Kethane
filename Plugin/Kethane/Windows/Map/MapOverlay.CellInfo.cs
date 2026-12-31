using System;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Windows.Map;

/// <remarks>
/// The window with the contents of the cell under the mouse.
/// </remarks>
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
                var field = getField(definition, cell);
                GUILayout.Label(field != null ? Texts.FieldAmount(field) : deposit != null ? String.Format("{0:N1}", deposit.Value) : Texts.Get("Map_None"));
            }
            else
            {
                GUILayout.Label(Texts.Get("Map_NoData"));
            }

            GUILayout.EndHorizontal();
            showField(definition, cell);
        }

        GUILayout.EndVertical();
    }

    // null if the player does not know of one there
    private KethaneField getField(ResourceDefinition definition, Cell cell)
    {
        var data = KethaneData.Current[definition.Resource][body];
        var fields = data.Resources as IFieldResources;
        return fields != null && (revealAll || data.IsCellScanned(cell)) ? fields.GetField(cell) : null;
    }

    // more about the field under the mouse, for generators that have them
    private void showField(ResourceDefinition definition, Cell cell)
    {
        var field = getField(definition, cell);
        if (field == null) { return; }
        GUILayout.Label(Texts.FieldName((IFieldResources)KethaneData.Current[definition.Resource][body].Resources, field));
        GUILayout.Label(Texts.FieldHealth(field));
        if (!field.IsKnown) { GUILayout.Label(Texts.Get("Map_NotTested")); }
        else if (field.Depth > 0) { GUILayout.Label(Texts.Format("Map_Depth", field.Depth.ToString("N0"))); }
        var recovery = Texts.FieldRecovery(field);
        if (recovery != null) { GUILayout.Label(recovery); }
    }
}
