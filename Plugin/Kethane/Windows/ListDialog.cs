using System.Collections.Generic;
using Kethane.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace Kethane.Windows;

/// <summary>
/// A stock PopupDialog with a list that scrolls, above the map or the Space Center. What is next to it can still
/// be used.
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
    private readonly WindowTracker tracker;
    private PopupDialog dialog;
    // frames until KSP has finished the layout
    private int settling;

    public ListDialog(string name)
    {
        this.name = name;
        tracker = new WindowTracker(name + "Lock", new Vector2(0.5f, 0.5f));
    }

    // Unity's null check: also false once the dialog is destroyed
    public bool IsOpen { get { return dialog != null; } }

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
        var options = new MultiOptionDialog(name, "", title, HighLogic.UISkin, new Rect(tracker.Position.x, tracker.Position.y, width, height),
            new DialogGUIVerticalLayout(parts.ToArray()));
        var spawned = PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), options, false, HighLogic.UISkin, false);
        dialog = spawned;
        tracker.Start(spawned);
        ScrollToTop();

        // also when the player closes it, or the scene ends
        spawned.onDestroy.AddListener(() =>
        {
            if (!ReferenceEquals(dialog, spawned)) { return; }
            dialog = null;
            tracker.Stop();
        });
    }

    public void Close()
    {
        if (!IsOpen) { return; }
        var closing = dialog;
        dialog = null;
        closing.Dismiss();
        tracker.Stop();
    }

    public void ScrollToTop()
    {
        settling = 3;
    }

    public bool IsPointerOver()
    {
        return tracker.IsPointerOver();
    }

    // every frame while it can be open
    public void Update(bool visible)
    {
        if (!IsOpen) { return; }
        tracker.SetVisible(visible);
        tracker.Update();

        if (settling <= 0) { return; }
        settling--;
        var scroll = dialog.GetComponentInChildren<ScrollRect>();
        if (scroll == null) { return; }
        scroll.verticalNormalizedPosition = 1;
        ScrollForwarder.AddTo(scroll);
    }
}
