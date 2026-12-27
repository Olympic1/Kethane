using System.Collections.Generic;
using System.Globalization;
using Kethane.Deposits;
using Kethane.Modules.Detector;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Windows.Map;

/// <summary>
/// The window behind the toolbar button: a stock PopupDialog. MapOverlay decides when it is on screen (only while
/// the map is).
/// </summary>
internal static class MapWindow
{
    private const string DialogName = "KethaneMapWindow";
    private const float Width = 260;
    private const float ContentWidth = Width - StockUI.DialogMargins;

    // By default right of the middle of the screen, so that it does not cover the body.
    private static readonly WindowTracker tracker = new WindowTracker("KethaneMapWindowLock", new Vector2(
        Misc.Parse(SettingsManager.GetValue("MapWindowX"), 0.8f),
        Misc.Parse(SettingsManager.GetValue("MapWindowY"), 0.7f)));

    private static PopupDialog dialog;

    // Unity's null check: also false once the dialog is destroyed
    public static bool IsOpen { get { return dialog != null; } }

    public static void Open(MapOverlay overlay, Callback onClosedByGame)
    {
        if (IsOpen) { return; }

        var rows = new List<DialogGUIBase>
        {
            new DialogGUIHorizontalLayout(TextAnchor.MiddleCenter,
                new DialogGUIButton("<", () => MapOverlay.SelectNextResource(-1), hasMultipleResources, 30, 30, false, HighLogic.UISkin.button),
                new DialogGUIFlexibleSpace(),
                new DialogGUILabel(() => "<b>" + Texts.ResourceName(MapOverlay.SelectedResource) + "</b>"),
                new DialogGUIFlexibleSpace(),
                new DialogGUIButton(">", () => MapOverlay.SelectNextResource(1), hasMultipleResources, 30, 30, false, HighLogic.UISkin.button)),
            new DialogGUILabel(MapOverlay.GetScanProgress, true),
            new DialogGUIToggle(() => MapOverlay.ShowOverlay, Texts.Get("Window_ShowMap"), b => MapOverlay.ShowOverlay = b),
            new DialogGUIToggle(() => MapOverlay.AutoShow, Texts.Get("Window_AutoShow"), b => MapOverlay.AutoShow = b),
            new DialogGUIToggle(() => KethaneDetector.ScanningSound, Texts.Get("Window_ScanTone"), setScanningSound),
        };

        rows.Add(new DialogGUISpace(6));
        rows.Add(new DialogGUIButton(Texts.Get("Window_Fields"), FieldsWindow.Toggle, FieldsWindow.CanOpen, ContentWidth, 30, false, HighLogic.UISkin.button));
        rows.Add(new DialogGUIButton(LogbookWindow.GetButtonText, LogbookWindow.Toggle, LogbookWindow.HasPages, ContentWidth, 30, false, HighLogic.UISkin.button));

        if (MapOverlay.DebugEnabled)
        {
            rows.Add(new DialogGUISpace(6));
            rows.Add(new DialogGUILabel("<b>" + Texts.Get("Window_Debug") + "</b>", true));
            rows.Add(new DialogGUIToggle(() => MapOverlay.RevealAll, Texts.Get("Window_RevealAll"), b => overlay.SetRevealAll(b)));
            rows.Add(new DialogGUIButton(() => Texts.Format("Window_ResetBody", overlay.BodyName), overlay.ResetBodyData, () => overlay.HasBody, ContentWidth, 30, false, HighLogic.UISkin.button));
            rows.Add(new DialogGUIButton(Texts.Get("Window_ResetConfig"), overlay.ResetGeneratorConfig, () => overlay.HasBody, ContentWidth, 30, false, HighLogic.UISkin.button));
            rows.Add(new DialogGUIButton(() => Texts.Get(MapOverlay.RevealAll ? "Window_ExportAll" : "Window_ExportScanned"), MapOverlay.Export, () => KethaneData.Current != null, ContentWidth, 30, false, HighLogic.UISkin.button));
        }

        rows.Add(new DialogGUISpace(6));
        // dismisses the window, which ends in onClosedByGame below
        rows.Add(new DialogGUIButton(Texts.Get("Window_Close"), () => { }, ContentWidth, 30, true, HighLogic.UISkin.button));

        var rect = new Rect(tracker.Position.x, tracker.Position.y, Width, 100);
        var options = new MultiOptionDialog(DialogName, "", Texts.Get("Window_Title"), HighLogic.UISkin, rect, new DialogGUIVerticalLayout(rows.ToArray()));
        var spawned = PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), options, false, HighLogic.UISkin, false);
        dialog = spawned;
        tracker.Start(spawned);

        // Closed by the player (button or Escape). Close() clears dialog
        // first, so that does not count.
        spawned.onDestroy.AddListener(() =>
        {
            if (!ReferenceEquals(dialog, spawned)) { return; }
            dialog = null;
            tracker.Stop();
            savePosition();
            onClosedByGame();
        });
    }

    public static void Close()
    {
        if (!IsOpen) { return; }
        var closing = dialog;
        dialog = null;
        closing.Dismiss();
        tracker.Stop();
        savePosition();
    }

    // every frame while the window is open
    public static void Update()
    {
        tracker.Update();
    }

    public static bool IsPointerOver()
    {
        return tracker.IsPointerOver();
    }

    private static void savePosition()
    {
        SettingsManager.SetValue("MapWindowX", tracker.Position.x.ToString(CultureInfo.InvariantCulture));
        SettingsManager.SetValue("MapWindowY", tracker.Position.y.ToString(CultureInfo.InvariantCulture));
    }

    public static void SetVisible(bool visible)
    {
        tracker.SetVisible(visible);
    }

    private static bool hasMultipleResources()
    {
        return MapOverlay.ResourceCount > 1;
    }

    // the toggle also calls back when it is only synchronized
    private static void setScanningSound(bool enabled)
    {
        if (KethaneDetector.ScanningSound != enabled)
        {
            KethaneDetector.ScanningSound = enabled;
        }
    }
}
