using System;
using System.Globalization;
using Kethane.Utilities;

namespace Kethane.Story;

/// <summary>
/// The most of one event that has happened in this game, and where. Saved, so that a page that is added later can
/// also be found.
/// </summary>
internal class StoryFact
{
    public StoryEvent Event;
    public string Resource;
    public double Amount;
    // the internal name, null if unknown
    public string Body;
    // for the name of the field, -1 without one
    public int Field = -1;

    // null if it is from a version with other events
    public static StoryFact Load(ConfigNode node)
    {
        StoryEvent storyEvent;
        if (!Enum.TryParse(node.GetValue("event"), out storyEvent)) { return null; }
        return new StoryFact
        {
            Event = storyEvent,
            Resource = node.GetValue("Resource"),
            Amount = Misc.Parse(node.GetValue("Amount"), 0.0),
            Body = node.GetValue("Body"),
            Field = Misc.Parse(node.GetValue("Field"), -1),
        };
    }

    public void Save(ConfigNode node)
    {
        node.AddValue("event", Event.ToString());
        node.AddValue("Resource", Resource);
        node.AddValue("Amount", Amount.ToString("G17", CultureInfo.InvariantCulture));
        if (Body != null) { node.AddValue("Body", Body); }
        if (Field >= 0) { node.AddValue("Field", Field); }
    }
}
