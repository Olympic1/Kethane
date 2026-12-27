using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Kethane.Utilities;

namespace Kethane.Story;

/// <summary>
/// A KethaneStoryPage node from the configs: one page of the logbook. Other mods can add their own.
/// </summary>
public class StoryPage
{
    private static IList<StoryPage> all;

    // in the order of the configs
    public static IList<StoryPage> All
    {
        get { return all ?? (all = loadAll()); }
    }

    // refers to the page in the saved games
    public string Name { get; private set; }
    public string Chapter { get; private set; }
    public string Title { get; private set; }
    public string Author { get; private set; }
    public string Text { get; private set; }

    // the play styles that have this page
    private readonly List<PlayStyle> styles = new List<PlayStyle>();
    private readonly List<StoryCondition> conditions;

    public StoryPage(ConfigNode node)
    {
        Name = node.GetValue("name");
        if (String.IsNullOrEmpty(Name)) { throw new FormatException("page without a name"); }
        Chapter = node.GetValue("chapter");
        Title = node.GetValue("title") ?? Name;
        Author = node.GetValue("author");
        Text = node.GetValue("text") ?? "";

        foreach (var name in node.GetValues("PlayStyle"))
        {
            PlayStyle style;
            if (!Enum.TryParse(name, out style)) { throw new FormatException("unknown play style '" + name + "'"); }
            styles.Add(style);
        }
        conditions = node.GetNodes("Condition").Select(n => new StoryCondition(n)).ToList();
        if (conditions.Count == 0) { throw new FormatException("page without a Condition"); }
    }

    // the current play style has this page
    internal bool IsInPlayStyle
    {
        get { return styles.Count == 0 || styles.Contains(KethaneParameters.CurrentStyle); }
    }

    // all conditions have to be met
    internal bool IsMet(Logbook logbook)
    {
        return IsInPlayStyle && conditions.All(c => c.IsMet(logbook));
    }

    // with who wrote it, and the names of the place where it was found
    public string GetSignedText(FoundPage found)
    {
        var text = Text.Replace("[Body]", found.GetBodyInText()).Replace("[Field]", found.GetFieldInText());
        return Author != null ? text + "\n\n<i>" + Author + "</i>" : text;
    }

    // Where it happened: the last condition that has a place.
    internal StoryFact GetPlace(Logbook logbook)
    {
        return conditions.Select(c => logbook.GetFact(c.Event, c.Resource)).LastOrDefault(f => f != null);
    }

    private static IList<StoryPage> loadAll()
    {
        var pages = new List<StoryPage>();
        foreach (var node in GameDatabase.Instance.GetConfigNodes("KethaneStoryPage"))
        {
            try
            {
                var page = new StoryPage(node);
                if (pages.Any(p => p.Name == page.Name))
                {
                    Log.Warning(String.Format("Duplicate story page {0}, ignoring", page.Name));
                    continue;
                }
                pages.Add(page);
            }
            catch (FormatException e)
            {
                Log.Warning(String.Format("Story page {0} ignored: {1}", node.GetValue("name"), e.Message));
            }
        }
        Log.Info(String.Format("Loaded {0} story pages", pages.Count));
        return new ReadOnlyCollection<StoryPage>(pages);
    }
}
