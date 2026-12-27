using System;
using System.Globalization;
using System.Linq;
using Kethane.Deposits;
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

    // null for a page of a mod that has been removed
    internal StoryPage Page
    {
        get { return StoryPage.All.FirstOrDefault(p => p.Name == Name); }
    }

    // the name for the player, null without a place
    internal string BodyName
    {
        get
        {
            var body = Body != null ? FlightGlobals.Bodies.FirstOrDefault(b => b.name == Body) : null;
            return body != null ? body.displayName.LocalizeRemoveGender() : null;
        }
    }

    // for the middle of a sentence: KSP writes "The Mun"
    internal string GetBodyInText()
    {
        const string article = "The ";
        var name = BodyName ?? Texts.Get("Story_NoBody");
        return name.StartsWith(article, StringComparison.Ordinal) ? "the " + name.Substring(article.Length) : name;
    }

    internal string GetFieldInText()
    {
        return Field >= 0 ? Texts.Format("Story_Field", KethaneField.GetName(Field)) : Texts.Get("Story_NoField");
    }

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
