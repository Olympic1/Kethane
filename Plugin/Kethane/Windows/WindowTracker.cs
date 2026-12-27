using UnityEngine;

namespace Kethane.Windows;

/// <summary>
/// Follows a stock PopupDialog while it is open: remembers where it is, and keeps input on it away from the map or the
/// Space Center behind it. Everything next to the window can still be used.
/// </summary>
internal class WindowTracker
{
    // Everything in the map that listens to clicks. Not CAMERACONTROLS: that
    // also stops the camera from moving to its place when the map opens.
    private const ControlTypes MapControls = ControlTypes.MAP_UI | ControlTypes.TARGETING | ControlTypes.MANNODE_ADDEDIT | ControlTypes.MANNODE_DELETE;
    // the buildings and the camera
    private const ControlTypes SpaceCenterControls = ControlTypes.KSC_FACILITIES | ControlTypes.CAMERACONTROLS;
    // what opens the pause menu
    private const ControlTypes PauseControls = ControlTypes.PAUSE | ControlTypes.KSC_UI;

    private readonly string lockName;
    private PopupDialog dialog;
    private bool isVisible;
    private ControlTypes lockedControls = ControlTypes.None;
    // the right or middle mouse button was pressed on the window
    private bool cameraButtonHeld;
    // frames until KSP has finished the layout of a new window
    private int settling;

    // the middle of the window, as a fraction of the screen
    public Vector2 Position { get; private set; }

    public WindowTracker(string lockName, Vector2 position)
    {
        this.lockName = lockName;
        Position = position;
    }

    public void Start(PopupDialog dialog)
    {
        this.dialog = dialog;
        isVisible = true;
        settling = 3;
    }

    public void Stop()
    {
        dialog = null;
        cameraButtonHeld = false;
        setLock(ControlTypes.None);
    }

    // every frame while the window is open
    public void Update()
    {
        if (dialog == null) { return; }

        updatePosition();

        // In mouse look (double right click) the hidden mouse is kept in the
        // middle of the screen: it is not really on a window there, and the
        // click that ends mouse look has to get through.
        var isOver = !CameraMouseLook.MouseLocked && IsPointerOver();
        var controls = ControlTypes.None;

        // dragging the window may continue outside of it
        if (isOver || lockedControls != ControlTypes.None && Input.GetMouseButton(0))
        {
            controls = HighLogic.LoadedScene == GameScenes.SPACECENTER ? SpaceCenterControls : MapControls;
        }

        // Turning the camera of the map is the only camera control that does not
        // check for windows itself. A turn that started outside may continue.
        if (isOver && (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))) { cameraButtonHeld = true; }
        if (!Input.GetMouseButton(1) && !Input.GetMouseButton(2)) { cameraButtonHeld = false; }
        // not only CAMERACONTROLS: then the camera would turn along with the body, and jump back afterwards
        if (cameraButtonHeld) { controls = ControlTypes.All; }

        // double clicks on the map ignore the lock
        if (controls != ControlTypes.None) { Mouse.Left.ClearMouseState(); }

        // Escape closes the window: it should not open the pause menu in the same frame
        if (isVisible && (Input.GetKey(KeyCode.Escape) || Input.GetKeyUp(KeyCode.Escape))) { controls |= PauseControls; }

        setLock(controls);
    }

    public bool IsPointerOver()
    {
        return dialog != null && dialog.gameObject.activeSelf
            && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)dialog.popupWindow.transform, Input.mousePosition, getCamera());
    }

    // hidden with the rest of the UI (F2)
    public void SetVisible(bool visible)
    {
        // not from activeSelf: KSP also switches off a dialog that it is closing
        if (dialog == null || isVisible == visible) { return; }
        isVisible = visible;
        dialog.gameObject.SetActive(visible);
    }

    // KSP moves a new window to its starting position once its size is known. That is only exact at a UI scale of 100%,
    // so it is put in its place here.
    private void updatePosition()
    {
        var window = (RectTransform)dialog.popupWindow.transform;
        if (settling > 0)
        {
            settling--;
            Vector3 world;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(window, new Vector2(Position.x * Screen.width, Position.y * Screen.height), getCamera(), out world))
            {
                window.position = world;
            }
        }
        else
        {
            var center = RectTransformUtility.WorldToScreenPoint(getCamera(), window.position);
            Position = new Vector2(Mathf.Clamp(center.x / Screen.width, 0.05f, 0.95f), Mathf.Clamp(center.y / Screen.height, 0.05f, 0.95f));
        }
    }

    private Camera getCamera()
    {
        var canvas = dialog.GetComponentInParent<Canvas>();
        if (canvas != null) { canvas = canvas.rootCanvas; }
        return canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }

    private void setLock(ControlTypes controls)
    {
        if (lockedControls == controls) { return; }
        if (lockedControls != ControlTypes.None) { InputLockManager.RemoveControlLock(lockName); }
        if (controls != ControlTypes.None) { InputLockManager.SetControlLock(controls, lockName); }
        lockedControls = controls;
    }
}
