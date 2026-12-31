using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using GeodesicGrid;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Deposits.Generators;

/// <summary>
/// Deposits as polygons, without different kinds. The first generator of Kethane: saved games refer to it by name.
/// </summary>
internal class LegacyResourceGenerator : IResourceGenerator
{
    private GeneratorConfiguration config;

    public LegacyResourceGenerator(ConfigNode node)
    {
        config = new GeneratorConfiguration(node);
    }

    public IBodyResources Load(CelestialBody body, ConfigNode node)
    {
        return new BodyDeposits(config.ForBody(body), node);
    }

    private class GeneratorConfiguration
    {
        public float MinRadius { get; private set; }
        public float MaxRadius { get; private set; }
        public double MinQuantity { get; private set; }
        public double MaxQuantity { get; private set; }
        public int MinVertices { get; private set; }
        public int MaxVertices { get; private set; }
        public float RadiusVariance { get; private set; }
        public int DepositCount { get; private set; }
        public int NumberOfTries { get; private set; }
        public bool CanReplenish { get; private set; }
        public double MinHalfLife { get; private set; }
        public double MaxHalfLife { get; private set; }
        // for deposits without a half-life: days on Kerbin to grow from 10% to 90%, 0 for never
        public double RecoveryDays { get; private set; } = KethaneField.DefaultRecoveryDays;

        private Dictionary<string, GeneratorConfiguration> bodies = new Dictionary<string, GeneratorConfiguration>();

        public GeneratorConfiguration(ConfigNode node)
        {
            load(node);
            foreach (var bodyNode in node.GetNodes("Body"))
            {
                var body = (GeneratorConfiguration)this.MemberwiseClone();
                body.load(bodyNode);
                bodies[bodyNode.GetValue("name")] = body;
            }
        }

        public GeneratorConfiguration ForBody(CelestialBody body)
        {
            return bodies.ContainsKey(body.name) ? bodies[body.name] : this;
        }

        private void load(ConfigNode node)
        {
            MinRadius = Misc.Parse(node.GetValue("MinRadius"), MinRadius);
            MaxRadius = Misc.Parse(node.GetValue("MaxRadius"), MaxRadius);
            MinQuantity = Misc.Parse(node.GetValue("MinQuantity"), MinQuantity);
            MaxQuantity = Misc.Parse(node.GetValue("MaxQuantity"), MaxQuantity);
            MinVertices = Misc.Parse(node.GetValue("MinVertices"), MinVertices);
            MaxVertices = Misc.Parse(node.GetValue("MaxVertices"), MaxVertices);
            RadiusVariance = Misc.Parse(node.GetValue("RadiusVariance"), RadiusVariance);
            DepositCount = Misc.Parse(node.GetValue("DepositCount"), DepositCount);
            NumberOfTries = Misc.Parse(node.GetValue("NumberOfTries"), NumberOfTries);
            CanReplenish = Misc.Parse(node.GetValue("CanReplenish"), CanReplenish);
            MinHalfLife = Misc.Parse(node.GetValue("MinHalfLife"), MinHalfLife);
            MaxHalfLife = Misc.Parse(node.GetValue("MaxHalfLife"), MaxHalfLife);
            RecoveryDays = Misc.Parse(node.GetValue("RecoveryDays"), RecoveryDays);
        }
    }

    private class BodyDeposits : IBodyResources, IFieldResources
    {
        private readonly List<Deposit> deposits;
        private readonly int seed;
        // the field of each cell, found when it is first needed
        private KethaneField[] byCell;

        private static System.Random seedGenerator = new System.Random();

        public double MaxQuantity { get; private set; }

        public BodyDeposits(GeneratorConfiguration resource, ConfigNode node)
        {
            if (node == null) { node = new ConfigNode(); }

            this.deposits = new List<Deposit>();
            this.seed = Misc.Parse(node.GetValue("Seed"), seedGenerator.Next());

            var random = new System.Random(seed);

            for (int i = 0; i < resource.DepositCount; i++)
            {
                float R = random.Range(resource.MinRadius, resource.MaxRadius);
                for (int j = 0; j < resource.NumberOfTries; j++)
                {
                    Vector2 Pos = new Vector2(random.Range(R, 360 - R), random.Range(R, 180 - R));
                    var deposit = Deposit.Generate(Pos, R, random, resource);
                    if (!deposits.Any(d => d.Shape.Vertices.Any(v => deposit.Shape.PointInPolygon(new Vector2(v.x, v.y)))) && !deposit.Shape.Vertices.Any(v => deposits.Any(d => d.Shape.PointInPolygon(new Vector2(v.x, v.y)))))
                    {
                        deposits.Add(deposit);
                        break;
                    }
                }
            }

            foreach (var deposit in deposits) { deposit.Field.RecoveryTime = resource.RecoveryDays * KethaneField.Day; }

            if (resource.CanReplenish)
            {
                // generated separately to allow updating older saves without messing with their deposits due to changes in the RNG sequence.
                for (int i = 0; i < deposits.Count; i++)
                {
                    // MinHalfLife and MaxHalfLife are specified in hours
                    double halflife = 3600 * random.Range(resource.MinHalfLife, resource.MaxHalfLife);
                    // the same time from 10% to 90% as with that half-life
                    if (halflife > 0) { deposits[i].Field.RecoveryTime = halflife * Math.Log(9) / Math.Log(2); }
                }
            }

            var depositValues = node.GetValues("Deposit");
            for (int i = 0; i < Math.Min(deposits.Count, depositValues.Length); i++)
            {
                var split = depositValues[i].Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                deposits[i].Field.Load(
                    Misc.Parse(split[0], deposits[i].Field.InitialQuantity),
                    split.Length >= 2 ? Misc.Parse(split[1], 0.0) : 0,
                    split.Length >= 3 && Misc.Parse(split[2], false),
                    split.Length >= 4 ? Misc.Parse(split[3], false) : (bool?)null,
                    split.Length >= 5 ? Misc.Parse(split[4], 0.0) : 0);
            }

            // not from the random numbers above: that would change the deposits
            var names = KethaneField.PickNames(deposits.Count, new System.Random(seed));
            for (int i = 0; i < deposits.Count; i++) { deposits[i].Field.NameIndex = names[i]; }
            foreach (var field in Fields) { field.FindCells = findCells; }

            MaxQuantity = resource.MaxQuantity;
        }

        public IEnumerable<KethaneField> Fields { get { return deposits.Select(d => d.Field); } }

        public KethaneField GetField(Cell cell)
        {
            findCells();
            return byCell[cell.Index];
        }

        private void findCells()
        {
            if (byCell != null) { return; }
            byCell = new KethaneField[Cell.CountAtLevel(KethaneData.GridLevel)];
            var cells = deposits.ToDictionary(d => d.Field, d => new List<Cell>());
            foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
            {
                var deposit = getDeposit(cell);
                if (deposit == null) { continue; }
                byCell[cell.Index] = deposit.Field;
                cells[deposit.Field].Add(cell);
            }
            foreach (var pair in cells) { pair.Key.Cells = pair.Value.AsReadOnly(); }
        }

        public string GetTypeTitle(KethaneField field)
        {
            return null;
        }

        private Deposit getDeposit(Cell cell)
        {
            var pos = cell.Position;
            var lat = (float)(Math.Atan2(pos.y, Math.Sqrt(pos.x * pos.x + pos.z * pos.z)) * 180 / Math.PI);
            var lon = (float)(Math.Atan2(pos.z, pos.x) * 180 / Math.PI);

            var x = lon + 180f;
            var y = 90f - lat;

            return deposits.FirstOrDefault(d => d.Shape.PointInPolygon(new Vector2(x, y)));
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
            node.AddValue("Seed", seed);
            foreach (var field in Fields)
            {
                field.StartClock();
                node.AddValue("Deposit", String.Format(CultureInfo.InvariantCulture, "{0:G17},{1:G17},{2},{3},{4:G17}", field.LastQuantity, field.LastTime, field.HasDied, field.IsTested, field.TestedTime));
            }
            return node;
        }
    }

    private class Deposit
    {
        public readonly Polygon Shape;
        public readonly KethaneField Field;

        public Deposit(Polygon shape, double quantity)
        {
            Shape = shape;
            Field = new KethaneField { InitialQuantity = quantity };
            Field.Load(quantity, 0, false, false);
        }

        public static Deposit Generate(Vector2 Pos, float radius, System.Random random, GeneratorConfiguration resource)
        {
            var initialQuantity = random.Range(resource.MinQuantity, resource.MaxQuantity);

            var vertices = new List<Vector2>();
            int vertexCount = random.Next(resource.MinVertices, resource.MaxVertices);
            for (int i = 0; i < vertexCount; i++)
            {
                float randomRadius = random.Range(resource.RadiusVariance * radius, radius);
                float angle = 2.0f * (float)Math.PI * ((float)i / (float)vertexCount);
                float x = Pos.x + randomRadius * (float)Math.Cos(angle);
                float z = Pos.y - randomRadius * (float)Math.Sin(angle);

                vertices.Add(new Vector2(x, z));
            }
            var Shape = new Polygon(vertices.ToArray());

            return new Deposit(Shape, initialQuantity);
        }
    }

    private class Polygon
    {
        private Vector2[] _vertices;

        public Polygon(Vector2[] vertices)
        {
            _vertices = vertices.ToArray();
        }

        public ReadOnlyCollection<Vector2> Vertices
        {
            get { return new ReadOnlyCollection<Vector2>(_vertices); }
        }

        public bool PointInPolygon(Vector2 p)
        {
            bool isInside = false;
            for (int i = 0, j = _vertices.Length - 1; i < _vertices.Length; j = i++)
            {
                if (((_vertices[i].y > p.y) != (_vertices[j].y > p.y)) &&
                (p.x < (_vertices[j].x - _vertices[i].x) * (p.y - _vertices[i].y) / (_vertices[j].y - _vertices[i].y) + _vertices[i].x))
                {
                    isInside = !isInside;
                }
            }
            return isInside;
        }
    }
}
