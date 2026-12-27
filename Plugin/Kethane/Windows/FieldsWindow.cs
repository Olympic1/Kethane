using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Utilities;
using Kethane.Windows.Map;

namespace Kethane.Windows;

/// <summary>
/// The fields that have been found on the body in the map, opened from the Kethane window. A click on a field shows
/// where it is. They can be sorted, and filtered by their kind.
/// </summary>
internal static class FieldsWindow
{
    private enum SortOrder
    {
        Contents,
        Capacity,
        Fill,
        Name,
    }

    private struct Row
    {
        public KethaneField Field;
        public DialogGUIButton Button;
    }

    private static readonly ListDialog dialog = new ListDialog("KethaneFieldsWindow");

    private static readonly List<Row> rows = new List<Row>();
    // stays the same for the next time
    private static SortOrder order;
    // the kind that is shown, null for all
    private static string kind;

    // called in every frame: without a look at all cells
    public static bool CanOpen()
    {
        var data = getData();
        return data != null && data.Resources is IFieldResources && (MapOverlay.RevealAll || data.ScannedFraction > 0);
    }

    public static void Open()
    {
        if (!CanOpen()) { return; }
        var body = MapOverlay.GetMapBody();
        var data = getData();
        var fields = (IFieldResources)data.Resources;
        var title = Texts.Format("Fields_Title", body.displayName.LocalizeRemoveGender());

        rows.Clear();
        kind = null;
        rows.AddRange(sort(fields.Fields.Where(f => MapOverlay.GetShownCells(data, f).Any()))
            .Select(f => new Row { Field = f, Button = getButton(body, data, f) }));
        if (rows.Count == 0)
        {
            dialog.Open(title, 6, null, new[] { new DialogGUILabel(Texts.Get("Fields_None"), ListDialog.RowWidth) });
            return;
        }
        dialog.Open(title, 6, getHeader(fields), rows.Select(r => r.Button).ToArray());
    }

    public static void Close()
    {
        dialog.Close();
    }

    // every frame while the map is open
    public static void Update()
    {
        dialog.Update();
    }

    private static BodyResourceData getData()
    {
        var body = MapOverlay.GetMapBody();
        return KethaneData.Current != null && body != null ? KethaneData.Current.GetBodyData(MapOverlay.SelectedResource, body) : null;
    }

    private static DialogGUIButton getButton(CelestialBody body, BodyResourceData data, KethaneField field)
    {
        var text = "<b>" + Texts.FieldName((IFieldResources)data.Resources, field) + "</b>\n" + Texts.Format("Fields_Contents", Texts.FieldHealth(field), Texts.FieldAmount(field));
        return new DialogGUIButton(text, () => MapOverlay.ShowField(body, data, field), ListDialog.RowWidth, 44, true, HighLogic.UISkin.button)
        {
            OptionEnabledCondition = () => kind == null || field.Type == kind,
        };
    }

    // two buttons that go through the choices
    private static DialogGUIBase getHeader(IFieldResources fields)
    {
        // by the name of the type; the deposits of an older game have none
        var titles = rows.Select(r => r.Field).Where(f => f.Type != null).GroupBy(f => f.Type).ToDictionary(g => g.Key, g => fields.GetTypeTitle(g.First()));
        var kinds = new List<string> { null };
        kinds.AddRange(titles.Keys.OrderBy(k => titles[k]));

        // next to each other, with the space that KSP puts between them
        const float width = (ListDialog.ContentWidth - 4) / 2;
        return new DialogGUIHorizontalLayout(
            new DialogGUIButton(() => Texts.Format("Fields_Sort", Texts.Get("Fields_Sort_" + order)), selectNextOrder, () => rows.Count > 1, width, 30, false, HighLogic.UISkin.button),
            new DialogGUIButton(() => Texts.Format("Fields_Kind", kind != null ? titles[kind] : Texts.Get("Fields_Kind_All")), () =>
            {
                kind = kinds[(kinds.IndexOf(kind) + 1) % kinds.Count];
                dialog.ScrollToTop();
            }, () => kinds.Count > 2, width, 30, false, HighLogic.UISkin.button));
    }

    private static void selectNextOrder()
    {
        order = (SortOrder)(((int)order + 1) % Enum.GetValues(typeof(SortOrder)).Length);
        foreach (var field in sort(rows.Select(r => r.Field)))
        {
            rows.Find(r => r.Field == field).Button.uiItem.transform.SetAsLastSibling();
        }
        dialog.ScrollToTop();
    }

    // the most first, or by name
    private static List<KethaneField> sort(IEnumerable<KethaneField> fields)
    {
        var byName = fields.OrderBy(f => f.Name);
        switch (order)
        {
            case SortOrder.Contents: return byName.OrderByDescending(f => f.Quantity).ToList();
            case SortOrder.Capacity: return byName.OrderByDescending(f => f.InitialQuantity).ToList();
            case SortOrder.Fill: return byName.OrderByDescending(f => f.Fill).ToList();
            default: return byName.ToList();
        }
    }
}
