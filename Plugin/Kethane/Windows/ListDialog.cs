using System.Collections.Generic;
using Kethane.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace Kethane.Windows;

/// <summary>
/// A stock PopupDialog above the map with a list that scrolls. Nothing else can be used while it is open.
/// </summary>
internal class ListDialog
{
    private const float width = 460;
    private const float height = 480;
    public const float ContentWidth = width - StockUI.DialogMargins;
    // without the scroll bar and the margins
    public const float RowWidth = ContentWidth - 34;

    private const float buttonHeight = 30;

    private readonly string name;
    private PopupDialog dialog;
    // frames until KSP has finished the layout
    private int settling;

    public ListDialog(string name)
    {
        this.name = name;
    }

    // Unity's null check: also false once the dialog is destroyed
    public bool IsOpen { get { return dialog != null; } }

    private string lockName { get { return name + "Lock"; } }

    // the header stays above the list, and may be null
    public void Open(string title, float spacing, DialogGUIBase header, IEnumerable<DialogGUIBase> rows)
    {
        if (IsOpen) { return; }

        var items = new List<DialogGUIBase> { new DialogGUIContentSizer(ContentSizeFitter.FitMode.Unconstrained, ContentSizeFitter.FitMode.PreferredSize, true) };
        items.AddRange(rows);

        var list = new DialogGUIVerticalLayout(10, 100, spacing, new RectOffset(8, 24, 8, 8), TextAnchor.UpperLeft, items.ToArray());
        var parts = new List<DialogGUIBase>();
        if (header != null) { parts.Add(header); }
        parts.Add(new DialogGUIScrollList(new Vector2(ContentWidth, height - 80 - (header != null ? buttonHeight + 4 : 0)), false, true, list));
        parts.Add(new DialogGUIButton(Texts.Get("Window_Close"), () => { }, ContentWidth, buttonHeight, true, HighLogic.UISkin.button));
        var options = new MultiOptionDialog(name, "", title, HighLogic.UISkin, new Rect(0.5f, 0.5f, width, height),
            new DialogGUIVerticalLayout(parts.ToArray()));
        var spawned = PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), options, false, HighLogic.UISkin, true);
        dialog = spawned;
        ScrollToTop();
        // The dialog does not stop clicks on the map itself. Everything has to be locked: with only a part of it, the
        // camera of the map stands still on the body, turns along with it and jumps back afterwards.
        InputLockManager.SetControlLock(ControlTypes.All, lockName);

        // also when the player closes it, or the scene ends
        spawned.onDestroy.AddListener(() =>
        {
            if (!ReferenceEquals(dialog, spawned)) { return; }
            dialog = null;
            InputLockManager.RemoveControlLock(lockName);
        });
    }

    public void Close()
    {
        if (!IsOpen) { return; }
        var closing = dialog;
        dialog = null;
        closing.Dismiss();
        InputLockManager.RemoveControlLock(lockName);
    }

    public void ScrollToTop()
    {
        settling = 3;
    }

    // every frame while the map is open
    public void Update()
    {
        if (!IsOpen) { return; }
        // double clicks on the map ignore the lock
        Mouse.Left.ClearMouseState();

        if (settling <= 0) { return; }
        settling--;
        var scroll = dialog.GetComponentInChildren<ScrollRect>();
        if (scroll == null) { return; }
        scroll.verticalNormalizedPosition = 1;
        ScrollForwarder.AddTo(scroll);
    }
}
