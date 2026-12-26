using System;
using System.Collections.Generic;
using GeodesicGrid;
using Kethane.Deposits;

using Kethane.Utilities;

namespace Kethane.Windows.Map;

/// <summary>
/// The height of the terrain in each cell, read once for each body.
/// </summary>
public class TerrainData
{
    private static readonly Dictionary<string, TerrainData> bodies = new Dictionary<string, TerrainData>();

    public static void Clear()
    {
        bodies.Clear();
    }

    public static TerrainData ForBody(CelestialBody body)
    {
        if (body == null) { throw new ArgumentException("Body may not be null"); }
        if (!bodies.ContainsKey(body.name))
        {
            bodies[body.name] = new TerrainData(body);
        }
        return bodies[body.name];
    }

    private readonly CellMap<float> heightRatios;

    private TerrainData(CelestialBody body)
    {
        if (body.pqsController == null) { throw new ArgumentException("Body doesn't have a PQS controller"); }
        var timer = System.Diagnostics.Stopwatch.StartNew();
        heightRatios = new CellMap<float>(KethaneData.GridLevel, c => (float)(body.pqsController.GetSurfaceHeight(c.Position) / body.pqsController.radius));
        Log.Info(String.Format("Terrain heights of {0} read ({1}ms)", body.name, timer.ElapsedMilliseconds));
    }

    public float GetHeightRatio(Cell cell)
    {
        return heightRatios[cell];
    }
}
