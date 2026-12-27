using System.Collections.Generic;
using System.Linq;

namespace Kethane.Story;

/// <summary>
/// A KethaneStoryChapter node from the configs: the title above its pages in the logbook.
/// </summary>
internal static class StoryChapter
{
    // The names of the chapters with one of these pages, in the order of the configs. Null for pages without one.
    public static IEnumerable<string> Sort(IEnumerable<StoryPage> pages)
    {
        var names = pages.Select(p => p.Chapter).Distinct().ToList();
        var known = getNodes().Select(n => n.GetValue("name")).Distinct().ToList();
        return known.Where(names.Contains).Concat(names.Except(known));
    }

    public static string GetTitle(string name)
    {
        return getNodes().Where(n => n.GetValue("name") == name).Select(n => n.GetValue("title")).FirstOrDefault(t => t != null) ?? name;
    }

    private static ConfigNode[] getNodes()
    {
        return GameDatabase.Instance.GetConfigNodes("KethaneStoryChapter");
    }
}
