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
    // its plains and mountains too.
    internal class TerrainMap
    {
        private const double Pole = 65;

        private readonly double[] heights;
        // the largest difference with a neighbour
        private readonly double[] slopes;
        private readonly bool ocean;
        private readonly double flatSlope;
        private readonly double steepSlope;
        private readonly double highland;

        public TerrainMap(Func<Cell, double> heightAt, bool ocean)
        {
            this.ocean = ocean;
            var count = Cell.CountAtLevel(KethaneData.GridLevel);
            heights = new double[count];
            slopes = new double[count];
            foreach (var cell in Cell.AtLevel(KethaneData.GridLevel)) { heights[cell.Index] = heightAt(cell); }

            var land = new List<uint>();
            foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
            {
                slopes[cell.Index] = cell.GetNeighbors(KethaneData.GridLevel).Max(n => Math.Abs(heights[n.Index] - heights[cell.Index]));
                if (!IsSea(cell)) { land.Add(cell.Index); }
            }
            if (land.Count == 0) { return; }

            var landSlopes = land.Select(i => slopes[i]).OrderBy(s => s).ToList();
            var landHeights = land.Select(i => heights[i]).OrderBy(h => h).ToList();
            flatSlope = landSlopes[(int)(land.Count * 0.4)];
            steepSlope = landSlopes[(int)(land.Count * 0.6)];
            highland = landHeights[(int)(land.Count * 0.6)];
        }

        public bool IsSea(Cell cell)
        {
            return ocean && heights[cell.Index] < 0;
        }

        public bool Suits(Cell cell, Terrain terrain)
        {
            switch (terrain)
            {
                case Terrain.Land: return !IsSea(cell);
                case Terrain.Flat: return !IsSea(cell) && slopes[cell.Index] <= flatSlope;
                case Terrain.Mountains: return !IsSea(cell) && slopes[cell.Index] >= steepSlope && heights[cell.Index] >= highland;
                case Terrain.Sea: return IsSea(cell);
                case Terrain.Poles: return Math.Abs(cell.Position.normalized.y) >= Math.Sin(Pole * Math.PI / 180);
                default: return true;
            }
        }
    }
}
