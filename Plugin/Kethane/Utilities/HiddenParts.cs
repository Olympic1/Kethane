using KSP.UI.Screens;
using UnityEngine;

namespace Kethane.Utilities;

/// <summary>
/// Keeps the old parts of Kethane out of the part list of the editor. They are only there for old saves and craft files.
/// TechHidden and a part without a category are not enough: the search and the advanced filters still show it.
/// </summary>
[KSPAddon(KSPAddon.Startup.EditorAny, false)]
internal class HiddenParts : MonoBehaviour
{
    private const string filterId = "KethaneHiddenParts";

    public void Start()
    {
        if (EditorPartList.Instance == null) { return; }
        EditorPartList.Instance.ExcludeFilters.AddFilter(new EditorPartListFilter<AvailablePart>(filterId, isShown));
        EditorPartList.Instance.Refresh();
    }

    public void OnDestroy()
    {
        if (EditorPartList.Instance != null) { EditorPartList.Instance.ExcludeFilters.RemoveFilter(filterId); }
    }

    // only our own parts: other mods decide for themselves
    private static bool isShown(AvailablePart part)
    {
        return !(part.TechHidden && part.category == PartCategories.none && part.partUrl != null && part.partUrl.StartsWith("Kethane/"));
    }
}
