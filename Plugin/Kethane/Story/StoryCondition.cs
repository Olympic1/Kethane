using System;
using System.Linq;
using Kethane.Utilities;

namespace Kethane.Story;

/// <summary>
/// A Condition node of a page: something that has to happen before the page is found.
/// </summary>
public class StoryCondition
{
    private const string defaultResource = "Kethane";

    public StoryEvent Event { get; private set; }
    public string Resource { get; private set; }
    // at least this much; what it means depends on the event
    public double Amount { get; private set; }
    // for PartUnlocked: any of these
    private readonly string[] parts;

    public StoryCondition(ConfigNode node)
    {
        StoryEvent storyEvent;
        var name = node.GetValue("event");
        if (!Enum.TryParse(name, out storyEvent) || !Enum.IsDefined(typeof(StoryEvent), storyEvent))
        {
            throw new FormatException("unknown event '" + name + "'");
        }
        Event = storyEvent;
        Resource = node.GetValue("Resource") ?? defaultResource;
        Amount = Misc.Parse(node.GetValue("Amount"), 1.0);
        // KSP replaces the underscores in the names of parts
        parts = node.GetValues("Part").Select(p => p.Replace('_', '.')).ToArray();
        if (Event == StoryEvent.PartUnlocked && parts.Length == 0)
        {
            throw new FormatException("PartUnlocked without a Part");
        }
    }

    internal bool IsMet(Logbook logbook)
    {
        switch (Event)
        {
            case StoryEvent.GameStarted:
                return true;
            case StoryEvent.PartUnlocked:
                return parts.Any(isUnlocked);
            default:
                var fact = logbook.GetFact(Event, Resource);
                return fact != null && fact.Amount >= Amount;
        }
    }

    private static bool isUnlocked(string partName)
    {
        var part = PartLoader.getPartInfoByName(partName);
        if (part == null) { return false; }
        // without the tech tree KSP calls every part available, also when it still has to be loaded
        return HighLogic.CurrentGame.Mode == Game.Modes.SANDBOX
            || ResearchAndDevelopment.Instance != null && ResearchAndDevelopment.PartTechAvailable(part);
    }
}
