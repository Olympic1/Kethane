using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Story;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Windows;

/// <summary>
/// All pages of the logbook that have been found, opened from the Kethane window in the map.
/// </summary>
internal static class LogbookWindow
{
    // the text of KSP is green already
    private const string newColor = "<color=#ffb000>";

    private static readonly Color lineColor = new Color(1, 1, 1, 0.25f);

    private static readonly ListDialog dialog = new ListDialog("KethaneLogbookWindow");

    public static bool HasPages()
    {
        return KethaneData.Current != null && KethaneData.Current.Logbook.Pages.Any();
    }

    public static bool HasNewPages()
    {
        return KethaneData.Current != null && KethaneData.Current.Logbook.NewPageCount > 0;
    }

    // for the button in the map window: with the number of new pages
    public static string GetButtonText()
    {
        var count = KethaneData.Current != null ? KethaneData.Current.Logbook.NewPageCount : 0;
        return count > 0 ? newColor + Texts.Format("Logbook_Button", count.ToString()) + "</color>" : Texts.Get("Logbook_Title");
    }

    public static void Open()
    {
        if (!HasPages()) { return; }
        var logbook = KethaneData.Current.Logbook;
        dialog.Open(Texts.Get("Logbook_Title"), 12, null, getRows(logbook));
        // the open window still shows which ones were new
        logbook.MarkAsSeen();
    }

    public static void Close()
    {
        dialog.Close();
    }

    // every frame while the map is open
    public static void Update()
    {
        dialog.Update();
    }

    // the chapters in the order of the story, their pages in the order in which they were found, with a line
    // between two pages
    private static IEnumerable<DialogGUIBase> getRows(Logbook logbook)
    {
        // a page of a mod that has been removed is still in the saved game
        var pages = logbook.Pages.Select(f => new { Found = f, Page = StoryPage.All.FirstOrDefault(p => p.Name == f.Name) }).Where(p => p.Page != null).ToList();
        foreach (var chapter in StoryChapter.Sort(pages.Select(p => p.Page)))
        {
            var found = pages.Where(p => p.Page.Chapter == chapter).ToList();
            if (chapter != null)
            {
                // a page that was found in another play style also counts
                var total = StoryPage.All.Count(p => p.Chapter == chapter && (p.IsInPlayStyle || found.Any(f => f.Page == p)));
                yield return getLabel("<size=18><b>" + StoryChapter.GetTitle(chapter) + "</b></size>\n<color=#a0a0a0>"
                    + Texts.Format("Logbook_Progress", found.Count.ToString(), total.ToString()) + "</color>");
            }
            var isFirst = true;
            foreach (var page in found)
            {
                if (!isFirst) { yield return new DialogGUIImage(new Vector2(ListDialog.RowWidth, 2), Vector2.zero, lineColor, Texture2D.whiteTexture); }
                isFirst = false;
                yield return getLabel("<b>" + page.Page.Title + "</b>" + (page.Found.IsNew ? "  " + newColor + "<b>" + Texts.Get("Logbook_New") + "</b></color>" : "") + "\n<color=#a0a0a0>" + getPlace(page.Found) + "</color>\n\n" + page.Page.GetSignedText());
            }
        }
    }

    private static DialogGUILabel getLabel(string text)
    {
        return new DialogGUILabel(text, ListDialog.RowWidth);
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
