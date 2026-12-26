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
    // The debug options in the map window
    public partial class MapOverlay
    {
        // the toggle also calls back when it is only synchronized
        internal void SetRevealAll(bool reveal)
        {
            if (revealAll == reveal) { return; }
            revealAll = reveal;
            refreshCellColors();
        }

        internal void ResetBodyData()
        {
            if (!HasBody) { return; }
            KethaneData.Current[resource.Resource].ResetBodyData(body);
            refreshCellColors();
        }

        internal void ResetGeneratorConfig()
        {
            if (!HasBody) { return; }
            KethaneData.Current.ResetGeneratorConfig(resource);
            refreshCellColors();
        }

        internal static void Export()
        {
            var sb = new StringBuilder();

            var cells = new CellMap<string>(KethaneData.GridLevel);
            foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
            {
                var pos = cell.Position;
                var lat = (float)(Math.Atan2(pos.y, Math.Sqrt(pos.x * pos.x + pos.z * pos.z)) * 180 / Math.PI);
                var lon = (float)(Math.Atan2(pos.z, pos.x) * 180 / Math.PI);
                cells[cell] = String.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},", cell.Index, lat, lon, pos.x, pos.y, pos.z);
            }

            sb.AppendLine("body,resource,cellId,lat,lon,x,y,z,scanned,quantity");

            foreach (var body in FlightGlobals.Bodies)
            {
                foreach (var resource in KethaneController.ResourceDefinitions)
                {
                    foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
                    {
                        var scanned = KethaneData.Current[resource.Resource][body].IsCellScanned(cell);
                        var deposit = KethaneData.Current[resource.Resource][body].Resources.GetQuantity(cell);

                        sb.Append(String.Format("{0},{1},", body.name, resource.Resource));
                        sb.Append(cells[cell]);
                        sb.Append(scanned ? "true" : "false");
                        if ((revealAll || scanned) && deposit != null)
                        {
                            sb.Append(String.Format(CultureInfo.InvariantCulture, ",{0}", deposit.Value));
                        }
                        else
                        {
                            sb.Append(",");
                        }
                        sb.AppendLine();
                    }
                }
            }

            KSP.IO.File.WriteAllText<KethaneController>(sb.ToString(), "kethane_export.csv");
        }
    }
}
