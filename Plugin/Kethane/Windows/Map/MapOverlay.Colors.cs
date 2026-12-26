using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Utilities;
using KSP.Localization;
using KSP.UI.Screens;
using UnityEngine;

namespace Kethane.Windows.Map
{
    // The colours of the cells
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
            var color = (revealAll ? deposit != null : scanned) ? getDepositColor(resource, bodyResources, deposit) : colorUnknown;
            return color;
        }

		public static Color32 GetCellColor(Cell cell, BodyResourceData bodyResources, ResourceDefinition resource)
		{
            var deposit = bodyResources.Resources.GetQuantity(cell);
            var scanned = bodyResources.IsCellScanned(cell);
            var color = (revealAll ? deposit != null : scanned) ? getDepositColor(resource, bodyResources, deposit) : colorUnknown;
            return color;
		}

        private static Color32 getDepositColor(ResourceDefinition definition, BodyResourceData bodyResources, double? deposit)
        {
            Color32 color;
            if (deposit != null)
            {
                var ratio = (float)(deposit.Value / bodyResources.Resources.MaxQuantity);
                color = (Color32)(definition.ColorFull * ratio + definition.ColorEmpty * (1 - ratio));
            }
            else
            {
                color = colorEmpty;
            }
            return color;
        }
    }
}
