using System;
using System.Collections.Generic;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Deposits.Generators;

/// <remarks>
/// The Generator node: how many fields, and the kinds of fields.
/// </remarks>
internal partial class ReservoirGenerator
{
    internal enum Terrain
    {
        Any,
        // all land outside the poles
        Land,
        Flat,
        // also hills, but no mountains
        Lowland,
        Mountains,
        // no coasts and lakes
        Sea,
        // only the land there, without mountains
        Poles,
    }

    internal class FieldType
    {
        public string Name;
        public string Title;
        public Terrain Terrain;
        // how common it is, compared with the others
        public double Weight = 1;
        // degrees, seen from the middle of the body
        public double MinRadius = 5;
        public double MaxRadius = 10;
        // metres
        public double MinDepth = 100;
        public double MaxDepth = 1000;
        public double MinQuantity = 50000;
        public double MaxQuantity = 2500000;
        // days on Kerbin to grow from 10% to 90%, 0 for never
        public double RecoveryDays = KethaneField.DefaultRecoveryDays;

        public FieldType(ConfigNode node)
        {
            Name = node.GetValue("name");
            Load(node);
        }

        public FieldType(FieldType other, ConfigNode node)
        {
            Name = other.Name;
            Title = other.Title;
            Terrain = other.Terrain;
            Weight = other.Weight;
            MinRadius = other.MinRadius;
            MaxRadius = other.MaxRadius;
            MinDepth = other.MinDepth;
            MaxDepth = other.MaxDepth;
            MinQuantity = other.MinQuantity;
            MaxQuantity = other.MaxQuantity;
            RecoveryDays = other.RecoveryDays;
            Load(node);
        }

        private void Load(ConfigNode node)
        {
            Title = node.GetValue("title") ?? Title ?? Name;
            var terrain = node.GetValue("Terrain");
            if (terrain != null)
            {
                try
                {
                    Terrain = (Terrain)Enum.Parse(typeof(Terrain), terrain, true);
                }
                catch (ArgumentException)
                {
                    Log.Warning(String.Format("Unknown terrain '{0}' for field type {1}", terrain, Name));
                }
            }
            Weight = Misc.Parse(node.GetValue("Weight"), Weight);
            MinRadius = Misc.Parse(node.GetValue("MinRadius"), MinRadius);
            MaxRadius = Misc.Parse(node.GetValue("MaxRadius"), MaxRadius);
            MinDepth = Misc.Parse(node.GetValue("MinDepth"), MinDepth);
            MaxDepth = Misc.Parse(node.GetValue("MaxDepth"), MaxDepth);
            MinQuantity = Misc.Parse(node.GetValue("MinQuantity"), MinQuantity);
            MaxQuantity = Misc.Parse(node.GetValue("MaxQuantity"), MaxQuantity);
            RecoveryDays = Misc.Parse(node.GetValue("RecoveryDays"), RecoveryDays);
        }
    }

    // The settings for all bodies, or for one with its own Body node
    internal class Settings
    {
        public int MinFields;
        public int MaxFields;
        public List<FieldType> Types = new List<FieldType>();

        private readonly Dictionary<string, Settings> bodies = new Dictionary<string, Settings>();

        public Settings(ConfigNode node)
        {
            load(node);
            foreach (var bodyNode in node.GetNodes("Body"))
            {
                var name = bodyNode.GetValue("name");
                if (name != null) { bodies[name] = new Settings(this, bodyNode); }
            }
        }

        private Settings(Settings all, ConfigNode node)
        {
            MinFields = all.MinFields;
            MaxFields = all.MaxFields;
            Types.AddRange(all.Types);
            load(node);
        }

        private void load(ConfigNode node)
        {
            MinFields = Misc.Parse(node.GetValue("MinFields"), MinFields);
            MaxFields = Misc.Parse(node.GetValue("MaxFields"), MaxFields);
            // in a Body: only what is different there, or a type of its own
            foreach (var typeNode in node.GetNodes("FieldType"))
            {
                var index = Types.FindIndex(t => t.Name == typeNode.GetValue("name"));
                if (index < 0) { Types.Add(new FieldType(typeNode)); }
                else { Types[index] = new FieldType(Types[index], typeNode); }
            }
        }

        public Settings ForBody(string name)
        {
            Settings body;
            return bodies.TryGetValue(name, out body) ? body : this;
        }
    }
}
