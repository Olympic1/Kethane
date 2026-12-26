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
        var places = settings.Types.Where(t => t.Weight > 0).ToDictionary(t => t, t => Cell.AtLevel(KethaneData.GridLevel).Where(c => map.Suits(c, t.Terrain)).ToList());
        var room = places.ToDictionary(p => p.Key, p => getRoom(p.Key, p.Value.Count));
        var types = room.Keys.Where(t => room[t] > 0).ToList();

        var count = random.Next(settings.MinFields, Math.Max(settings.MinFields, settings.MaxFields) + 1);
        // those with the fewest places choose first
        foreach (var type in divide(room, count, random).OrderBy(t => places[t].Count))
        {
            var field = place(type, places[type], fields, map, taken, random);
            // no room left: another kind instead
            foreach (var other in types.Where(t => t != type).OrderBy(t => random.Next()))
            {
                if (field != null) { break; }
                field = place(other, places[other], fields, map, taken, random);
            }
            if (field == null) { break; }
            fields.Add(field);
        }

        // every field on a body has its own name
        var numbers = Enumerable.Range(0, Math.Max(NameCount, fields.Count)).OrderBy(n => n / NameCount).ThenBy(n => random.Next()).ToList();
        for (int i = 0; i < fields.Count; i++) { fields[i].NameIndex = numbers[i]; }
        return fields;
    }

    // as many as there are names in the English localization
    internal const int NameCount = 48;

    // Follows the weights closely, so that no kind is missing by chance.
    private static List<FieldType> divide(Dictionary<FieldType, int> room, int count, System.Random random)
    {
        var list = new List<FieldType>();
        while (list.Count < count)
        {
            var next = room.Where(p => list.Count(t => t == p.Key) < p.Value)
                .OrderByDescending(p => p.Key.Weight / (list.Count(t => t == p.Key) + random.Range(0.3, 0.7)))
                .Select(p => p.Key).FirstOrDefault();
            if (next == null) { break; }
            list.Add(next);
        }
        return list;
    }

    // How many fields of a type fit in its terrain, with space in between.
    private static int getRoom(FieldType type, int places)
    {
        var fields = places / getSize((type.MinRadius + type.MaxRadius) / 2);
        return fields < 1 ? 0 : Math.Max(1, (int)(fields / 3));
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

    // An irregular shape around the middle, that stops where the terrain ends.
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
                if (!map.Allows(cell, terrain)) { continue; }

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
