using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using UnityEngine;

namespace Kethane.Deposits.Generators;

/// <remarks>
/// Finds places for the fields, and gives them their shape and contents.
/// </remarks>
internal partial class ReservoirGenerator
{
    internal static List<KethaneField> Generate(Settings settings, TerrainMap map, System.Random random)
    {
        var fields = new List<KethaneField>();
        // the cells of the fields, and those next to them
        var taken = new HashSet<uint>();
        var places = settings.Types.ToDictionary(t => t, t => Cell.AtLevel(KethaneData.GridLevel).Where(c => map.Suits(c, t.Terrain)).ToList());

        var count = random.Next(settings.MinFields, Math.Max(settings.MinFields, settings.MaxFields) + 1);
        // small or full bodies may have no room for all of them
        for (int tries = 0; fields.Count < count && tries < count * 30; tries++)
        {
            var type = pickType(settings.Types.Where(t => places[t].Count > 0), random);
            if (type == null) { break; }

            var field = place(type, places[type], fields, map, taken, random);
            if (field != null) { fields.Add(field); }
        }

        // every field on a body has its own name
        var numbers = Enumerable.Range(0, Math.Max(NameCount, fields.Count)).OrderBy(n => n / NameCount).ThenBy(n => random.Next()).ToList();
        for (int i = 0; i < fields.Count; i++) { fields[i].NameIndex = numbers[i]; }
        return fields;
    }

    // as many as there are names in the English localization
    internal const int NameCount = 48;

    private static FieldType pickType(IEnumerable<FieldType> types, System.Random random)
    {
        var list = types.Where(t => t.Weight > 0).ToList();
        var pick = random.NextDouble() * list.Sum(t => t.Weight);
        foreach (var type in list)
        {
            pick -= type.Weight;
            if (pick < 0) { return type; }
        }
        return list.LastOrDefault();
    }

    // the cells in a circle
    private static double getSize(double radius)
    {
        return Cell.CountAtLevel(KethaneData.GridLevel) * (1 - Math.Cos(radius * Math.PI / 180)) / 2;
    }

    // Far from the other fields, so that they are spread over the whole body.
    private static KethaneField place(FieldType type, List<Cell> places, List<KethaneField> fields, TerrainMap map, HashSet<uint> taken, System.Random random)
    {
        var free = places.Where(c => !taken.Contains(c.Index)).ToList();
        if (free.Count == 0) { return null; }

        var radius = random.Range(type.MinRadius, type.MaxRadius);
        var fullSize = getSize(radius);
        var middles = Enumerable.Range(0, 20).Select(i => free[random.Next(free.Count)])
            .OrderByDescending(c => fields.Select(f => -Vector3.Dot(f.Cells[0].Position.normalized, c.Position.normalized)).DefaultIfEmpty(0).Min()).ToList();

        // a smaller one only where the terrain has no room for more
        List<Cell> cells = null;
        foreach (var middle in middles)
        {
            var grown = grow(middle, radius, type.Terrain, map, taken, random);
            if (cells == null || grown.Count > cells.Count) { cells = grown; }
            if (cells.Count >= fullSize * 0.5) { break; }
        }
        if (cells.Count < 3) { return null; }

        foreach (var cell in cells)
        {
            taken.Add(cell.Index);
            foreach (var neighbor in cell.GetNeighbors(KethaneData.GridLevel)) { taken.Add(neighbor.Index); }
        }

        // large fields often hold more, but not always
        var size = type.MaxRadius > type.MinRadius ? (radius - type.MinRadius) / (type.MaxRadius - type.MinRadius) : 0.5;
        size *= Math.Min(1, cells.Count / fullSize);
        var quantity = type.MinQuantity + (type.MaxQuantity - type.MinQuantity) * (size + random.NextDouble()) / 2;
        return new KethaneField
        {
            Type = type.Name,
            Depth = Math.Round(random.Range(type.MinDepth, type.MaxDepth)),
            Quantity = quantity,
            InitialQuantity = quantity,
            Cells = cells.AsReadOnly(),
        };
    }

    // An irregular shape around the middle, that stops at the coast.
    private static List<Cell> grow(Cell middle, double radius, Terrain terrain, TerrainMap map, HashSet<uint> taken, System.Random random)
    {
        var up = middle.Position.normalized;
        var east = Vector3.Cross(Math.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right, up).normalized;
        var north = Vector3.Cross(up, east);

        // an oval with a few bulges
        var sizes = new double[5];
        var turns = new double[5];
        for (int i = 0; i < sizes.Length; i++)
        {
            sizes[i] = random.NextDouble() * (i == 0 ? 0.35 : 0.25 / i);
            turns[i] = random.NextDouble() * 2 * Math.PI;
        }

        var cells = new List<Cell> { middle };
        var visited = new HashSet<uint> { middle.Index };
        for (int i = 0; i < cells.Count; i++)
        {
            foreach (var cell in cells[i].GetNeighbors(KethaneData.GridLevel))
            {
                if (!visited.Add(cell.Index) || taken.Contains(cell.Index)) { continue; }
                if (terrain != Terrain.Any && terrain != Terrain.Poles && map.IsSea(cell) != (terrain == Terrain.Sea)) { continue; }

                var direction = cell.Position.normalized;
                var angle = Math.Atan2(Vector3.Dot(direction, north), Vector3.Dot(direction, east));
                var edge = 1.0;
                for (int j = 0; j < sizes.Length; j++)
                {
                    edge += sizes[j] * Math.Cos((j + 2) * angle + turns[j]);
                }
                var distance = Math.Acos(Math.Min(1, Vector3.Dot(direction, up))) * 180 / Math.PI;
                if (distance <= radius * edge) { cells.Add(cell); }
            }
        }
        return cells;
    }
}
