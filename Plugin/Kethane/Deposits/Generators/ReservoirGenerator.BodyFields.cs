using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GeodesicGrid;
using Kethane.Utilities;

namespace Kethane.Deposits.Generators;

/// <remarks>
/// The fields of one body.
/// </remarks>
internal partial class ReservoirGenerator
{
    private class BodyFields : IBodyResources, IFieldResources
    {
        private readonly List<KethaneField> fields;
        private readonly Dictionary<uint, KethaneField> byCell = new Dictionary<uint, KethaneField>();
        private readonly Settings settings;

        public BodyFields(List<KethaneField> fields, Settings settings)
        {
            this.fields = fields;
            this.settings = settings;
            foreach (var field in fields)
            {
                foreach (var cell in field.Cells) { byCell[cell.Index] = field; }
                var type = settings.Types.Find(t => t.Name == field.Type);
                field.RecoveryTime = (type != null ? type.RecoveryDays : KethaneField.DefaultRecoveryDays) * KethaneField.Day;
            }
            // for the colors in the map
            MaxQuantity = fields.Select(f => f.InitialQuantity).Concat(settings.Types.Select(t => t.MaxQuantity)).DefaultIfEmpty(1).Max();
        }

        public double MaxQuantity { get; private set; }

        public IEnumerable<KethaneField> Fields { get { return fields; } }

        public KethaneField GetField(Cell cell)
        {
            KethaneField field;
            return byCell.TryGetValue(cell.Index, out field) ? field : null;
        }

        public string GetTypeTitle(KethaneField field)
        {
            // the config first: the settings in a saved game keep the language
            // that the game was started in
            var title = KethaneController.ResourceDefinitions.SelectMany(d => d.Generator.GetNodes("FieldType"))
                .Where(n => n.GetValue("name") == field.Type).Select(n => n.GetValue("title")).FirstOrDefault(t => t != null);
            if (title != null) { return title; }

            var type = settings.Types.Find(t => t.Name == field.Type);
            return type != null ? type.Title : field.Type;
        }

        public double? GetQuantity(Cell cell)
        {
            var field = GetField(cell);
            return field != null ? field.Quantity : (double?)null;
        }

        public double Extract(Cell cell, double amount)
        {
            var field = GetField(cell);
            return field != null ? field.Extract(amount) : 0;
        }

        public ConfigNode Save()
        {
            var node = new ConfigNode();
            // also for a body without any: it was made, and stays empty
            node.AddValue("Fields", fields.Count);
            foreach (var field in fields)
            {
                field.StartClock();
                var bytes = new byte[field.Cells.Count * 2];
                for (int i = 0; i < field.Cells.Count; i++)
                {
                    var index = field.Cells[i].Index;
                    bytes[2 * i] = (byte)(index >> 8);
                    bytes[2 * i + 1] = (byte)index;
                }
                var fieldNode = node.AddNode("Field");
                fieldNode.AddValue("Type", field.Type);
                fieldNode.AddValue("NameIndex", field.NameIndex);
                fieldNode.AddValue("Depth", field.Depth.ToString(CultureInfo.InvariantCulture));
                fieldNode.AddValue("Quantity", field.LastQuantity.ToString("G17", CultureInfo.InvariantCulture));
                fieldNode.AddValue("LastTime", field.LastTime.ToString("G17", CultureInfo.InvariantCulture));
                if (field.HasDied) { fieldNode.AddValue("HasDied", true); }
                fieldNode.AddValue("IsTested", field.IsTested);
                if (field.TestedTime > 0) { fieldNode.AddValue("TestedTime", field.TestedTime.ToString("G17", CultureInfo.InvariantCulture)); }
                fieldNode.AddValue("InitialQuantity", field.InitialQuantity.ToString("G17", CultureInfo.InvariantCulture));
                fieldNode.AddValue("Cells", Misc.ToBase64String(bytes));
            }
            return node;
        }
    }
}
