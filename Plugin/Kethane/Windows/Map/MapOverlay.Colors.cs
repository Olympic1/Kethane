using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using UnityEngine;

namespace Kethane.Windows.Map;

/// <remarks>
/// The colours of the cells.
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
        if (!HasBody) { return; }
        var data = KethaneData.Current;
        var colors = new CellMap<Color32>(KethaneData.GridLevel, c => getCellColor(c, body, data));
        overlayRenderer.SetCellColors(colors);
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
        Color32 color;
        if (deposit != null)
        {
            var ratio = (float)(deposit.Value / bodyResources.Resources.MaxQuantity);
            var fields = bodyResources.Resources as IFieldResources;
            var field = fields != null ? fields.GetField(cell) : null;
            if (field != null && field.IsDead) { return colorDead; }
            if (field != null && field.InitialQuantity > 0)
            {
                // Mostly how full it is: a small field that is full would
                // otherwise look like a large one that is almost empty.
                var size = Mathf.Sqrt((float)(field.InitialQuantity / bodyResources.Resources.MaxQuantity));
                ratio = Mathf.Clamp01((float)(field.Quantity / field.InitialQuantity)) * (0.6f + 0.4f * size);
            }
            color = (Color32)(definition.ColorFull * ratio + definition.ColorEmpty * (1 - ratio));
        }
        else
        {
            color = colorEmpty;
        }
        return color;
    }
}
