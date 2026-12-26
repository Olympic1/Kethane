using System.Collections.Generic;
using System.Globalization;
using Kethane.Deposits;
using Kethane.Modules.Detector;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Windows.Map
{
    // The window behind the toolbar button: a stock PopupDialog. MapOverlay
    // decides when it is on screen (only while the map is).
    internal static class MapWindow
    {
        private const string DialogName = "KethaneMapWindow";
        private const float Width = 260;

        private const string LockName = "KethaneMapWindowLock";
        // Everything in the map that listens to clicks. Not CAMERACONTROLS: that
        // also stops the camera from moving to its place when the map opens.
        private const ControlTypes MapControls = ControlTypes.MAP_UI | ControlTypes.TARGETING | ControlTypes.MANNODE_ADDEDIT | ControlTypes.MANNODE_DELETE;

        private static PopupDialog dialog;
        private static ControlTypes lockedControls = ControlTypes.None;
        // the right or middle mouse button was pressed on the window
        private static bool cameraButtonHeld;
        // frames until KSP has finished the layout of a new window
        private static int settling;

        // Middle of the window, as a fraction of the screen. By default right
        // of the middle, so that it does not cover the body.
        private static Vector2 position = new Vector2(
            Misc.Parse(SettingsManager.GetValue("MapWindowX"), 0.8f),
            Misc.Parse(SettingsManager.GetValue("MapWindowY"), 0.7f));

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

            if (MapOverlay.DebugEnabled)
            {
                rows.Add(new DialogGUISpace(6));
                rows.Add(new DialogGUILabel("<b>" + Texts.Get("Window_Debug") + "</b>", true));
                rows.Add(new DialogGUIToggle(() => MapOverlay.RevealAll, Texts.Get("Window_RevealAll"), b => overlay.SetRevealAll(b)));
                rows.Add(new DialogGUIButton(() => Texts.Format("Window_ResetBody", overlay.BodyName), overlay.ResetBodyData, () => overlay.HasBody, Width - 20, 30, false, HighLogic.UISkin.button));
                rows.Add(new DialogGUIButton(Texts.Get("Window_ResetConfig"), overlay.ResetGeneratorConfig, () => overlay.HasBody, Width - 20, 30, false, HighLogic.UISkin.button));
                rows.Add(new DialogGUIButton(() => Texts.Get(MapOverlay.RevealAll ? "Window_ExportAll" : "Window_ExportScanned"), MapOverlay.Export, () => KethaneData.Current != null, Width - 20, 30, false, HighLogic.UISkin.button));
            }

            // dismisses the window, which ends in onClosedByGame below
            rows.Add(new DialogGUISpace(6));
            rows.Add(new DialogGUIButton(Texts.Get("Window_Close"), () => { }, Width - 20, 30, true, HighLogic.UISkin.button));

            // KSP moves the window to the position given here once its size is
            // known. That is only exact at a UI scale of 100%: see Update.
            var rect = new Rect(position.x, position.y, Width, 100);
            var options = new MultiOptionDialog(DialogName, "", Texts.Get("Window_Title"), HighLogic.UISkin, rect, new DialogGUIVerticalLayout(rows.ToArray()));
            var spawned = PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), options, false, HighLogic.UISkin, false);
            dialog = spawned;
            settling = 3;

            // Closed by the player (button or Escape). Close() clears dialog
            // first, so that does not count.
            spawned.onDestroy.AddListener(() =>
            {
                if (!ReferenceEquals(dialog, spawned)) { return; }
                dialog = null;
                unlock();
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
            unlock();
            savePosition();
        }

        // Every frame while the window is open: remembers where it is, and keeps
        // clicks and scrolling on it away from the map behind it.
        public static void Update()
        {
            if (!IsOpen) { return; }

            var window = (RectTransform)dialog.popupWindow.transform;
            if (settling > 0)
            {
                settling--;
                Vector3 world;
                if (RectTransformUtility.ScreenPointToWorldPointInRectangle(window, new Vector2(position.x * Screen.width, position.y * Screen.height), getCamera(), out world))
                {
                    window.position = world;
                }
            }
            else
            {
                var center = RectTransformUtility.WorldToScreenPoint(getCamera(), window.position);
                position = new Vector2(Mathf.Clamp(center.x / Screen.width, 0.05f, 0.95f), Mathf.Clamp(center.y / Screen.height, 0.05f, 0.95f));
            }

            // In mouse look (double right click) the hidden mouse is kept in the
            // middle of the screen: it is not really on a window there, and the
            // click that ends mouse look has to get through.
            var isOver = !CameraMouseLook.MouseLocked && IsPointerOver();
            var controls = ControlTypes.None;

            // dragging the window may continue outside of it
            if (isOver || lockedControls != ControlTypes.None && Input.GetMouseButton(0))
            {
                controls = MapControls;
            }

            // Turning the camera is the only camera control that does not check
            // for windows itself. A turn that started outside may continue.
            if (isOver && (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))) { cameraButtonHeld = true; }
            if (!Input.GetMouseButton(1) && !Input.GetMouseButton(2)) { cameraButtonHeld = false; }
            if (cameraButtonHeld) { controls |= ControlTypes.CAMERACONTROLS; }

            setLock(controls);
            // double clicks on the map ignore the lock
            if (controls != ControlTypes.None) { Mouse.Left.ClearMouseState(); }
        }

        public static bool IsPointerOver()
        {
            return IsOpen && dialog.gameObject.activeSelf
                && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)dialog.popupWindow.transform, Input.mousePosition, getCamera());
        }

        private static Camera getCamera()
        {
            var canvas = dialog.GetComponentInParent<Canvas>();
            if (canvas != null) { canvas = canvas.rootCanvas; }
            return canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        private static void setLock(ControlTypes controls)
        {
            if (lockedControls == controls) { return; }
            if (lockedControls != ControlTypes.None) { InputLockManager.RemoveControlLock(LockName); }
            if (controls != ControlTypes.None) { InputLockManager.SetControlLock(controls, LockName); }
            lockedControls = controls;
        }

        private static void unlock()
        {
            cameraButtonHeld = false;
            setLock(ControlTypes.None);
        }

        private static void savePosition()
        {
            SettingsManager.SetValue("MapWindowX", position.x.ToString(CultureInfo.InvariantCulture));
            SettingsManager.SetValue("MapWindowY", position.y.ToString(CultureInfo.InvariantCulture));
        }

        // hidden with the rest of the UI (F2)
        public static void SetVisible(bool visible)
        {
            if (IsOpen && dialog.gameObject.activeSelf != visible)
            {
                dialog.gameObject.SetActive(visible);
            }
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
}
