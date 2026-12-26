using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using UnityEngine;

namespace Kethane.Deposits.Generators;

/// <remarks>
/// Which cells suit which kind of field.
/// </remarks>
internal partial class ReservoirGenerator
{
    // Compares each cell with the rest of the body, so that a small moon has
    // its mountains too.
    internal class TerrainMap
    {
        // more points than cells: a mountain fits between the middles of two
        private const int HeightLevel = KethaneData.GridLevel + 1;
        private const double Pole = 65;
        // rise per metre: a small moon may have no flat land at all
        private const double FlatSlope = 0.05;
        // cells: a lake has no seabed field
        private const int SmallestSea = 60;

        private readonly double[] heights;
        // between the highest and lowest point in and around the cell
        private readonly double[] relief;
        private readonly bool ocean;
        private readonly HashSet<uint> sea = new HashSet<uint>();
        private readonly double flat;
        private readonly double hilly;
        private readonly double steep;
        private readonly double flattest;

        public TerrainMap(Func<Vector3, double> heightAt, double radius, bool ocean)
        {
            this.ocean = ocean;
            heights = new double[Cell.CountAtLevel(HeightLevel)];
            foreach (var cell in Cell.AtLevel(HeightLevel)) { heights[cell.Index] = heightAt(cell.Position.normalized); }

            var cells = Cell.AtLevel(KethaneData.GridLevel).ToList();
            var rough = new double[cells.Count];
            foreach (var cell in cells)
            {
                var around = cell.GetNeighbors(HeightLevel).Concat(cell.GetNeighbors(KethaneData.GridLevel)).Select(c => heights[c.Index]).ToList();
                rough[cell.Index] = Math.Max(heights[cell.Index], around.Max()) - Math.Min(heights[cell.Index], around.Min());
            }
            // smoothed, or a single hill would leave a hole in a field
            relief = new double[cells.Count];
            foreach (var cell in cells)
            {
                relief[cell.Index] = (rough[cell.Index] + cell.GetNeighbors(KethaneData.GridLevel).Average(c => rough[c.Index])) / 2;
            }

            if (ocean) { findSeas(cells, heightAt); }

            var land = cells.Where(c => !IsSea(c)).Select(c => relief[c.Index]).OrderBy(r => r).ToList();
            if (land.Count == 0) { return; }
            flat = land[(int)(land.Count * 0.45)];
            hilly = land[(int)(land.Count * 0.65)];
            steep = land[(int)(land.Count * 0.8)];
            // across the cell and its neighbours
            var width = 4 * Math.Sqrt(4 * Math.PI / cells.Count / 2 / Math.Sqrt(3)) * radius;
            flattest = FlatSlope * width;
        }

        private void findSeas(List<Cell> cells, Func<Vector3, double> heightAt)
        {
            // Also water on the edges and corners: a coast or the rim of a
            // crater often lies between the middles of two cells.
            var open = new HashSet<uint>(cells.Where(c => IsSea(c)
                && c.GetNeighbors(HeightLevel).All(IsSea)
                && c.GetVertices(KethaneData.GridLevel).All(p => heightAt(p) < 0)).Select(c => c.Index));

            var visited = new HashSet<uint>();
            foreach (var start in cells.Where(c => open.Contains(c.Index)))
            {
                if (!visited.Add(start.Index)) { continue; }
                var water = new List<Cell> { start };
                for (int i = 0; i < water.Count; i++)
                {
                    water.AddRange(water[i].GetNeighbors(KethaneData.GridLevel).Where(c => open.Contains(c.Index) && visited.Add(c.Index)).ToList());
                }
                if (water.Count >= SmallestSea) { sea.UnionWith(water.Select(c => c.Index)); }
            }
        }

        public bool IsSea(Cell cell)
        {
            return ocean && heights[cell.Index] < 0;
        }

        private static bool isPolar(Cell cell)
        {
            return Math.Abs(cell.Position.normalized.y) >= Math.Sin(Pole * Math.PI / 180);
        }

        // for the middle of a field
        public bool Suits(Cell cell, Terrain terrain)
        {
            return Allows(cell, terrain)
                && (terrain != Terrain.Flat || relief[cell.Index] <= Math.Min(flat, flattest))
                && (terrain != Terrain.Mountains || relief[cell.Index] >= steep)
                && (terrain != Terrain.Poles || isPolar(cell));
        }

        // for the rest of it: less strict, or the fields would be crumbs
        public bool Allows(Cell cell, Terrain terrain)
        {
            switch (terrain)
            {
                case Terrain.Any: return true;
                case Terrain.Sea: return sea.Contains(cell.Index);
                // no straight edge: it may end a bit outside the polar region
                case Terrain.Poles: return !IsSea(cell) && relief[cell.Index] <= hilly;
            }

            if (IsSea(cell) || isPolar(cell)) { return false; }
            switch (terrain)
            {
                case Terrain.Flat: return relief[cell.Index] <= Math.Min(hilly, flattest * 1.5);
                case Terrain.Lowland: return relief[cell.Index] <= hilly;
                case Terrain.Mountains: return relief[cell.Index] >= hilly;
                default: return true;
            }
        }

        // for the log: how much of the body suits each terrain
        public override string ToString()
        {
            var cells = Cell.AtLevel(KethaneData.GridLevel).ToList();
            return String.Join(", ", new[] { Terrain.Sea, Terrain.Poles, Terrain.Flat, Terrain.Lowland, Terrain.Mountains }
                .Select(t => String.Format("{0} {1:P0}", t, cells.Count(c => Suits(c, t)) / (double)cells.Count)).ToArray());
        }
    }
}
