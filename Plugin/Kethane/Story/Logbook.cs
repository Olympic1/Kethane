using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Utilities;

namespace Kethane.Story;

/// <summary>
/// The pages of the story that have been found in this game, and what has happened so far. KethaneData saves it.
/// </summary>
public partial class Logbook
{
    // in the order in which they were found
    private readonly List<FoundPage> pages = new List<FoundPage>();
    private readonly List<StoryFact> facts = new List<StoryFact>();

    public IEnumerable<FoundPage> Pages { get { return pages; } }

    public int NewPageCount { get { return pages.Count(p => p.IsNew); } }

    // the player has opened the logbook
    internal void MarkAsSeen()
    {
        foreach (var page in pages) { page.IsNew = false; }
    }

    internal static Logbook Load(ConfigNode node)
    {
        var logbook = new Logbook();
        if (node == null) { return logbook; }
        logbook.pages.AddRange(node.GetNodes("Page").Select(FoundPage.Load).Where(p => p.Name != null));
        logbook.facts.AddRange(node.GetNodes("Fact").Select(StoryFact.Load).Where(f => f != null));
        return logbook;
    }

    internal void Save(ConfigNode node)
    {
        foreach (var page in pages) { page.Save(node.AddNode("Page")); }
        foreach (var fact in facts) { fact.Save(node.AddNode("Fact")); }
    }

    // null if it has not happened yet
    internal StoryFact GetFact(StoryEvent storyEvent, string resource)
    {
        // called by the drills and converters in every step: without a query
        foreach (var fact in facts)
        {
            if (fact.Event == storyEvent && fact.Resource == resource) { return fact; }
        }
        return null;
    }

    // Something happened in the current game.
    internal static void Report(StoryEvent storyEvent, string resource, CelestialBody body, KethaneField field = null)
    {
        if (KethaneData.Current != null) { KethaneData.Current.Logbook.report(storyEvent, resource, 1, body, field); }
    }

    // only the most counts, and the place where that was
    private void report(StoryEvent storyEvent, string resource, double amount, CelestialBody body, KethaneField field)
    {
        var fact = GetFact(storyEvent, resource);
        if (fact != null && fact.Amount >= amount) { return; }
        if (fact == null)
        {
            fact = new StoryFact { Event = storyEvent, Resource = resource };
            facts.Add(fact);
        }
        fact.Amount = amount;
        fact.Body = body != null ? body.name : null;
        fact.Field = field != null ? field.NameIndex : -1;
    }

    // the seconds of game time between two pages, so that each one is read
    private const double pageInterval = 3600;

    private void findPages()
    {
        // a game from before there was a logbook gets all pages at once
        var isFirst = pages.Count == 0;
        if (!isFirst)
        {
            var passed = Planetarium.GetUniversalTime() - pages.Max(p => p.Time);
            if (passed >= 0 && passed < pageInterval) { return; }
        }

        var newPages = new List<FoundPage>();
        foreach (var page in StoryPage.All)
        {
            if (pages.Any(p => p.Name == page.Name) || !page.IsMet(this)) { continue; }
            var place = page.GetPlace(this);
            var found = new FoundPage
            {
                Name = page.Name,
                Time = Planetarium.GetUniversalTime(),
                Body = place != null ? place.Body : null,
                Field = place != null ? place.Field : -1,
                IsNew = true,
            };
            pages.Add(found);
            newPages.Add(found);
            Log.Info(String.Format("Logbook page found: {0}", page.Name));
            if (!isFirst) { break; }
        }
        showMessage(newPages);
    }
}
