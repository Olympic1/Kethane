using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Utilities;
using KSP.UI.Screens;

namespace Kethane.Story;

/// <remarks>
/// The stock messages about new pages.
/// </remarks>
public partial class Logbook
{
    // Pages that were found together, as in a game from before there was a logbook, share one message.
    private static void showMessage(IList<FoundPage> pages)
    {
        if (pages.Count == 0 || !KethaneParameters.HasLogbookMessages) { return; }

        var title = pages.Count == 1
            ? Texts.Format("Logbook_NewPage", pages[0].Page.Title)
            : Texts.Format("Logbook_NewPages", pages.Count.ToString());
        var text = String.Join("\n\n\n", pages.Select(p => "<b>" + p.Page.Title + "</b>\n\n" + p.Page.GetSignedText(p)).ToArray())
            + "\n\n\n<color=#a0a0a0>" + Texts.Get("Logbook_WhereToFind") + "</color>";
        MessageSystem.Instance.AddMessage(new MessageSystem.Message(title, text, MessageSystemButton.MessageButtonColor.GREEN, MessageSystemButton.ButtonIcons.MESSAGE));
    }
}
