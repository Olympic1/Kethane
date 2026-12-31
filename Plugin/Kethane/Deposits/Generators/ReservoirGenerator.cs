using System;
using System.Collections.Generic;
using GeodesicGrid;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Deposits.Generators;

/// <summary>
/// Makes fields of several kinds, each in the terrain that suits it. The
/// fields are saved completely: other terrain or another config does not
/// change the fields of an existing game.
/// </summary>
internal partial class ReservoirGenerator : IResourceGenerator
{
    private readonly Settings settings;

    public ReservoirGenerator(ConfigNode node)
    {
        settings = new Settings(node);
    }

    public IBodyResources Load(CelestialBody body, ConfigNode node)
    {
        var bodySettings = settings.ForBody(body.name);
        var fields = node != null && node.HasValue("Fields") ? load(node) : generate(body, bodySettings);
        return new BodyFields(fields, bodySettings);
    }

    private static List<KethaneField> generate(CelestialBody body, Settings settings)
    {
        // nothing to drill in on a star or a gas giant
        if (body.pqsController == null || settings.MaxFields <= 0) { return new List<KethaneField>(); }

        try
        {
            var map = new TerrainMap(p => body.pqsController.GetSurfaceHeight(p) - body.pqsController.radius, body.Radius, body.ocean);
            var fields = Generate(settings, map, new System.Random(seeds.Next()));
            Log.Info(String.Format("Made {0} fields on {1} ({2})", fields.Count, body.name, map));
            return fields;
        }
        catch (Exception e)
        {
            Log.Error(String.Format("Could not make fields on {0}:\n{1}", body.name, e));
            return new List<KethaneField>();
        }
    }

    // one for all bodies: new ones made at the same moment are all the same
    private static readonly System.Random seeds = new System.Random();

    private static List<KethaneField> load(ConfigNode node)
    {
        var fields = new List<KethaneField>();
        foreach (var fieldNode in node.GetNodes("Field"))
        {
            try
            {
                var bytes = Misc.FromBase64String(fieldNode.GetValue("Cells"));
                var cells = new List<Cell>();
                for (int i = 0; i + 1 < bytes.Length; i += 2)
                {
                    cells.Add(new Cell((uint)(bytes[i] << 8 | bytes[i + 1])));
                }
                var quantity = Misc.Parse(fieldNode.GetValue("Quantity"), 0.0);
                var field = new KethaneField
                {
                    Type = fieldNode.GetValue("Type"),
                    NameIndex = Math.Max(0, Misc.Parse(fieldNode.GetValue("NameIndex"), 0)),
                    Depth = Misc.Parse(fieldNode.GetValue("Depth"), 0.0),
                    InitialQuantity = Misc.Parse(fieldNode.GetValue("InitialQuantity"), quantity),
                    Cells = cells.AsReadOnly(),
                };
                field.Load(
                    quantity,
                    Misc.Parse(fieldNode.GetValue("LastTime"), 0.0),
                    Misc.Parse(fieldNode.GetValue("HasDied"), false),
                    fieldNode.HasValue("IsTested") ? Misc.Parse(fieldNode.GetValue("IsTested"), false) : (bool?)null,
                    Misc.Parse(fieldNode.GetValue("TestedTime"), 0.0));
                fields.Add(field);
            }
            catch (Exception e)
            {
                Log.Error("Could not load a field:\n" + e);
            }
        }
        return fields;
    }
}
