using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Story;
using Kethane.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace Kethane.Windows;

/// <summary>
/// All pages of the logbook that have been found: a stock PopupDialog, opened from the Kethane window in the map.
/// </summary>
internal static class LogbookWindow
{
    private const string DialogName = "KethaneLogbookWindow";
    private const float Width = 460;
    private const float Height = 480;
    // without the scroll bar and the margins
    private const float TextWidth = Width - 70;

    private const string LockName = "KethaneLogbookWindowLock";
    // Nothing else can be used while the window is open, but KSP does not stop clicks on the map itself.
    private const ControlTypes LockedControls = ControlTypes.MAP_UI | ControlTypes.TARGETING | ControlTypes.MANNODE_ADDEDIT | ControlTypes.MANNODE_DELETE | ControlTypes.CAMERACONTROLS;

    private static readonly Color lineColor = new Color(1, 1, 1, 0.25f);

    private static PopupDialog dialog;
    // frames until KSP has finished the layout of a new window
    private static int settling;

    // Unity's null check: also false once the dialog is destroyed
    public static bool IsOpen { get { return dialog != null; } }

    public static bool HasPages()
    {
        return KethaneData.Current != null && KethaneData.Current.Logbook.Pages.Any();
    }

    public static void Open()
    {
        if (IsOpen || !HasPages()) { return; }

        var rows = new List<DialogGUIBase> { new DialogGUIContentSizer(ContentSizeFitter.FitMode.Unconstrained, ContentSizeFitter.FitMode.PreferredSize, true) };
        rows.AddRange(getRows(KethaneData.Current.Logbook));

        var pages = new DialogGUIVerticalLayout(10, 100, 12, new RectOffset(8, 24, 8, 8), TextAnchor.UpperLeft, rows.ToArray());
        var options = new MultiOptionDialog(DialogName, "", Texts.Get("Logbook_Title"), HighLogic.UISkin, new Rect(0.5f, 0.5f, Width, Height),
            new DialogGUIVerticalLayout(
                new DialogGUIScrollList(new Vector2(Width - 20, Height - 80), false, true, pages),
                new DialogGUIButton(Texts.Get("Window_Close"), () => { }, Width - 20, 30, true, HighLogic.UISkin.button)));
        var spawned = PopupDialog.SpawnPopupDialog(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), options, false, HighLogic.UISkin, true);
        dialog = spawned;
        settling = 3;
        InputLockManager.SetControlLock(LockedControls, LockName);

        // also when the player closes it, or the scene ends
        spawned.onDestroy.AddListener(() =>
        {
            if (!ReferenceEquals(dialog, spawned)) { return; }
            dialog = null;
            InputLockManager.RemoveControlLock(LockName);
        });
    }

    public static void Close()
    {
        if (!IsOpen) { return; }
        var closing = dialog;
        dialog = null;
        closing.Dismiss();
        InputLockManager.RemoveControlLock(LockName);
    }

    // every frame while the map is open
    public static void Update()
    {
        if (!IsOpen) { return; }
        // double clicks on the map ignore the lock
        Mouse.Left.ClearMouseState();

        // start at the first page
        if (settling <= 0) { return; }
        settling--;
        var scroll = dialog.GetComponentInChildren<ScrollRect>();
        if (scroll != null) { scroll.verticalNormalizedPosition = 1; }
    }

    // the chapters in the order of the story, their pages in the order in which they were found, with a line
    // between two pages
    private static IEnumerable<DialogGUIBase> getRows(Logbook logbook)
    {
        // a page of a mod that has been removed is still in the saved game
        var pages = logbook.Pages.Select(f => new { Found = f, Page = StoryPage.All.FirstOrDefault(p => p.Name == f.Name) }).Where(p => p.Page != null).ToList();
        foreach (var chapter in StoryChapter.Sort(pages.Select(p => p.Page)))
        {
            if (chapter != null) { yield return getLabel("<size=18><b>" + StoryChapter.GetTitle(chapter) + "</b></size>"); }
            var isFirst = true;
            foreach (var page in pages.Where(p => p.Page.Chapter == chapter))
            {
                if (!isFirst) { yield return new DialogGUIImage(new Vector2(TextWidth, 2), Vector2.zero, lineColor, Texture2D.whiteTexture); }
                isFirst = false;
                yield return getLabel("<b>" + page.Page.Title + "</b>\n<color=#a0a0a0>" + getPlace(page.Found) + "</color>\n\n" + page.Page.GetSignedText());
            }
        }
    }

    private static DialogGUILabel getLabel(string text)
    {
        return new DialogGUILabel(text, TextWidth);
    }

    // when and where the page was found
    private static string getPlace(FoundPage page)
    {
        var date = KSPUtil.PrintDateCompact(page.Time, false);
        var body = page.Body != null ? FlightGlobals.Bodies.FirstOrDefault(b => b.name == page.Body) : null;
        if (body == null) { return date; }
        var place = body.displayName.LocalizeRemoveGender();
        return page.Field < 0 ? Texts.Format("Logbook_Place", date, place) : Texts.Format("Logbook_PlaceField", date, place, KethaneField.GetName(page.Field));
    }
}
