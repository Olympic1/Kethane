using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using UnityEngine;

namespace Kethane.Windows.Map;

/// <remarks>
/// The colors of the cells.
/// </remarks>
public partial class MapOverlay
{
    public void RefreshCellColor(Cell cell, CelestialBody body)
    {
        if (body != this.body || resource == null) { return; }
        overlayRenderer.SetCellColor(cell, getCellColor(cell, body, KethaneData.Current));
    }

    private void refreshCellColors()
    {
        fieldColors.Clear();
        nextFieldCheck = Time.unscaledTime + fieldInterval;
        if (!HasBody) { return; }
        var data = KethaneData.Current;
        var colors = new CellMap<Color32>(KethaneData.GridLevel, c => getCellColor(c, body, data));
        overlayRenderer.SetCellColors(colors);
    }

    // real seconds between two looks at the contents of the fields
    private const float fieldInterval = 1;

    private float nextFieldCheck;
    // as they are on the map now
    private readonly Dictionary<KethaneField, Color32> fieldColors = new Dictionary<KethaneField, Color32>();

    // Fields grow and are drilled while the map is open.
    private void updateFieldColors()
    {
        if (!HasBody || Time.unscaledTime < nextFieldCheck) { return; }
        nextFieldCheck = Time.unscaledTime + fieldInterval;

        var data = KethaneData.Current[resource.Resource][body];
        var fields = data.Resources as IFieldResources;
        if (fields == null) { return; }
        foreach (var field in fields.Fields)
        {
            var color = getFieldColor(resource, data, field);
            Color32 shown;
            if (fieldColors.TryGetValue(field, out shown) && shown.Equals(color)) { continue; }
            fieldColors[field] = color;
            setFieldColor(data, field, color);
        }
    }

    private void setFieldColor(BodyResourceData data, KethaneField field, Color32 color)
    {
        foreach (var cell in GetShownCells(data, field)) { overlayRenderer.SetCellColor(cell, color); }
    }

    // the part of a field that the player can see
    internal static IEnumerable<Cell> GetShownCells(BodyResourceData data, KethaneField field)
    {
        return revealAll ? field.Cells : field.Cells.Where(data.IsCellScanned);
    }

    private Color32 getCellColor(Cell cell, CelestialBody body, KethaneData data)
    {
        var bodyResources = data[resource.Resource][body];
        var deposit = bodyResources.Resources.GetQuantity(cell);
        var scanned = bodyResources.IsCellScanned(cell);
        var color = (revealAll ? deposit != null : scanned) ? getDepositColor(resource, bodyResources, cell, deposit) : colorUnknown;
        return color;
    }

    public static Color32 GetCellColor(Cell cell, BodyResourceData bodyResources, ResourceDefinition resource)
    {
        var deposit = bodyResources.Resources.GetQuantity(cell);
        var scanned = bodyResources.IsCellScanned(cell);
        var color = (revealAll ? deposit != null : scanned) ? getDepositColor(resource, bodyResources, cell, deposit) : colorUnknown;
        return color;
    }

    private static Color32 getDepositColor(ResourceDefinition definition, BodyResourceData bodyResources, Cell cell, double? deposit)
    {
        if (deposit == null) { return colorEmpty; }
        var fields = bodyResources.Resources as IFieldResources;
        var field = fields != null ? fields.GetField(cell) : null;
        return field != null ? getFieldColor(definition, bodyResources, field)
            : mixColors(definition, (float)(deposit.Value / bodyResources.Resources.MaxQuantity));
    }

    private static Color32 getFieldColor(ResourceDefinition definition, BodyResourceData bodyResources, KethaneField field)
    {
        if (field.IsDead) { return colorDead; }
        // Mostly how full it is: a small field that is full would otherwise look like a large one that is almost empty.
        var size = Mathf.Sqrt(Mathf.Min(1, (float)(field.GetKnownQuantity(field.InitialQuantity) / bodyResources.Resources.MaxQuantity)));
        return mixColors(definition, Mathf.Clamp01((float)field.Fill) * (0.6f + 0.4f * size));
    }

    private static Color32 mixColors(ResourceDefinition definition, float ratio)
    {
        return (Color32)(definition.ColorFull * ratio + definition.ColorEmpty * (1 - ratio));
    }
}
