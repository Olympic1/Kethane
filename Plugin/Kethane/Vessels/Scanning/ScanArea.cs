using System;
using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using UnityEngine;

namespace Kethane.Vessels.Scanning;

/// <summary>
/// The part of a body that a detector sees: a circle around the point below it. All angles are measured at the
/// centre of the body, unless they are the detector's own field of view.
/// </summary>
internal static class ScanArea
{
    // Even the smallest moon takes more than one look
    const double MaxHalfAngle = 30 * Math.PI / 180;

    // Looked up once: a scan visits hundreds of cells, and in time warp there
    // are many scans per physics step
    static Vector3[] positions;
    static Cell[][] neighbors;
    // the search that last visited a cell
    static int[] visited;
    static int search;

    // Half the width of the track, in radians. FieldOfView is in degrees.
    public static double GetHalfAngle(double radius, double altitude, double fieldOfView)
    {
        if (fieldOfView <= 0 || altitude <= 0)
        {
            return 0;
        }
        double view = Math.Min(fieldOfView, 170) * Math.PI / 360;
        double sin = (radius + altitude) / radius * Math.Sin(view);
        // looking past the edge of the body: up to the horizon
        double angle = sin < 1 ? Math.Asin(sin) - view : Math.Acos(radius / (radius + altitude));
        return Math.Min(angle, MaxHalfAngle);
    }

    // The lowest altitude with the widest track
    public static double GetBestAltitude(double radius, double maxAltitude, double fieldOfView)
    {
        double widest = GetHalfAngle(radius, maxAltitude, fieldOfView);
        if (widest < MaxHalfAngle)
        {
            return maxAltitude;
        }
        double low = 0;
        double high = maxAltitude;
        for (int i = 0; i < 40; i++)
        {
            double middle = (low + high) / 2;
            if (GetHalfAngle(radius, middle, fieldOfView) < widest)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }
        return high;
    }

    // The cell in the given direction (from the centre of the body, in its own
    // axes), and all cells with their centre inside the circle around it.
    public static void Find(Vector3 direction, double halfAngle, List<Cell> cells)
    {
        if (positions == null)
        {
            LookUpCells();
        }
        cells.Clear();
        search++;
        direction = direction.normalized;
        float cos = (float)Math.Cos(halfAngle);
        var start = Cell.Containing(direction, KethaneData.GridLevel);
        visited[start.Index] = search;
        cells.Add(start);
        if (halfAngle <= 0)
        {
            return;
        }
        for (int i = 0; i < cells.Count; i++)
        {
            var around = neighbors[cells[i].Index];
            for (int j = 0; j < around.Length; j++)
            {
                uint index = around[j].Index;
                if (visited[index] != search)
                {
                    visited[index] = search;
                    if (Vector3.Dot(positions[index], direction) >= cos)
                    {
                        cells.Add(around[j]);
                    }
                }
            }
        }
    }

    static void LookUpCells()
    {
        uint count = Cell.CountAtLevel(KethaneData.GridLevel);
        var directions = new Vector3[count];
        neighbors = new Cell[count][];
        visited = new int[count];
        foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
        {
            directions[cell.Index] = cell.Position.normalized;
            neighbors[cell.Index] = cell.GetNeighbors(KethaneData.GridLevel).ToArray();
        }
        positions = directions;
    }
}
