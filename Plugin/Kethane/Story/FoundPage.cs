using System.Globalization;
using Kethane.Utilities;

namespace Kethane.Story;

/// <summary>
/// A page that the player has found, with when and where.
/// </summary>
public class FoundPage
{
    public string Name { get; internal set; }
    public double Time { get; internal set; }
    // the internal name, null for a page without a place
    public string Body { get; internal set; }
    // for the name of the field, -1 without one
    public int Field { get; internal set; } = -1;
    // not yet seen in the logbook
    public bool IsNew { get; internal set; }

    internal static FoundPage Load(ConfigNode node)
    {
        return new FoundPage
        {
            Name = node.GetValue("name"),
            Time = Misc.Parse(node.GetValue("Time"), 0.0),
            Body = node.GetValue("Body"),
            Field = Misc.Parse(node.GetValue("Field"), -1),
            IsNew = Misc.Parse(node.GetValue("IsNew"), false),
        };
    }

    internal void Save(ConfigNode node)
    {
        node.AddValue("name", Name);
        node.AddValue("Time", Time.ToString("G17", CultureInfo.InvariantCulture));
        if (Body != null) { node.AddValue("Body", Body); }
        if (Field >= 0) { node.AddValue("Field", Field); }
        if (IsNew) { node.AddValue("IsNew", IsNew); }
    }
}
