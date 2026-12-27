using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kethane.Windows;

/// <summary>
/// The buttons of KSP keep the mouse wheel to themselves. This passes it on to the list that they are in.
/// </summary>
internal class ScrollForwarder : MonoBehaviour, IScrollHandler
{
    private ScrollRect scroll;

    public static void AddTo(ScrollRect scroll)
    {
        // the buttons, and whatever else in the list listens to the mouse wheel
        var items = scroll.content.GetComponentsInChildren<Selectable>(true).Select(s => s.gameObject)
            .Concat(scroll.content.GetComponentsInChildren<IScrollHandler>(true).OfType<Component>().Select(c => c.gameObject));
        foreach (var item in items.Distinct().ToList())
        {
            if (item.GetComponent<ScrollForwarder>() == null) { item.AddComponent<ScrollForwarder>().scroll = scroll; }
        }
    }

    public void OnScroll(PointerEventData data)
    {
        scroll.OnScroll(data);
    }
}
