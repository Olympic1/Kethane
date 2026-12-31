using System.Collections.Generic;
using System.Linq;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Modules.Drill;
using KSP.UI.Screens;
using UnityEngine;

namespace Kethane.Story;

/// <remarks>
/// What the logbook finds out by itself. In this way it also knows what happened before it was there, and while no
/// vessel was loaded.
/// </remarks>
public partial class Logbook
{
    // real seconds between two checks
    private const float interval = 1;
    // before the first one, so that KSP is ready with the saved messages and techs
    private const float startDelay = 2;

    // a field that lost less than this may only have been rounded when it was saved
    private const double rounding = 1e-4;
    private const double minDrained = 1e-6;

    private float nextCheck;

    // the bodies with new scans, for each resource; null before the first check
    private HashSet<KeyValuePair<string, CelestialBody>> scanned;

    // A deposit has been scanned in the current game.
    internal static void OnDepositScanned(string resource, CelestialBody body)
    {
        var logbook = KethaneData.Current != null ? KethaneData.Current.Logbook : null;
        // the first check looks at all bodies
        if (logbook != null && logbook.scanned != null) { logbook.scanned.Add(new KeyValuePair<string, CelestialBody>(resource, body)); }
    }

    internal void Update(KethaneData data)
    {
        if (nextCheck <= 0) { nextCheck = Time.unscaledTime + startDelay; }
        if (Time.unscaledTime < nextCheck || !MessageSystem.Ready) { return; }
        nextCheck = Time.unscaledTime + interval;

        // not in tutorials, scenarios and missions
        var game = HighLogic.CurrentGame;
        if (game == null || game.Mode != Game.Modes.SANDBOX && game.Mode != Game.Modes.CAREER && game.Mode != Game.Modes.SCIENCE_SANDBOX) { return; }

        // the first time after loading
        if (scanned == null) { KethaneSamples.NameSubjects(data); }
        checkScans(data);
        checkFields(data);
        findPages();
    }

    private void checkScans(KethaneData data)
    {
        if (scanned == null)
        {
            scanned = new HashSet<KeyValuePair<string, CelestialBody>>(KethaneController.ResourceDefinitions
                .SelectMany(d => FlightGlobals.Bodies.Select(b => new KeyValuePair<string, CelestialBody>(d.Resource, b))));
        }
        foreach (var place in scanned)
        {
            var bodyData = data.GetBodyData(place.Key, place.Value);
            if (bodyData != null && bodyData.ScannedFraction > 0) { checkScans(place.Key, place.Value, bodyData); }
        }
        scanned.Clear();
    }

    private void checkScans(string resource, CelestialBody body, BodyResourceData data)
    {
        var resources = data.Resources as IFieldResources;
        var found = resources != null ? resources.Fields.Where(f => f.Cells.Any(data.IsCellScanned)).ToList() : new List<KethaneField>();
        if (found.Count > 0)
        {
            report(StoryEvent.FieldFound, resource, 1, body, found[0]);
            var kinds = found.Where(f => f.Type != null).Select(f => f.Type).Distinct().Count();
            // the deposits of an older game have no kind: there each one counts
            report(StoryEvent.KindsFound, resource, kinds > 0 ? kinds : found.Count, body, null);
        }
        // deposits without fields: slower, but only until the first one
        else if (resources == null && GetFact(StoryEvent.FieldFound, resource) == null)
        {
            foreach (var cell in Cell.AtLevel(KethaneData.GridLevel))
            {
                if (!data.IsCellScanned(cell) || data.Resources.GetQuantity(cell) == null) { continue; }
                report(StoryEvent.FieldFound, resource, 1, body, null);
                break;
            }
        }
    }

    private void checkFields(KethaneData data)
    {
        foreach (var definition in KethaneController.ResourceDefinitions)
        {
            foreach (var body in FlightGlobals.Bodies)
            {
                var bodyData = data.GetBodyData(definition.Resource, body);
                var resources = bodyData != null ? bodyData.Resources as IFieldResources : null;
                if (resources == null) { continue; }
                foreach (var field in resources.Fields)
                {
                    if (field.HasFinishedTest) { report(StoryEvent.FieldTested, definition.Resource, 1, body, field); }
                    if (field.HasDied) { report(StoryEvent.FieldDied, definition.Resource, 1, body, field); }
                    var drained = 1 - field.LastFill;
                    // a small tank from a large field is less than that, but then a drill has already reported it
                    if (drained < (GetFact(StoryEvent.Drilled, definition.Resource) != null ? minDrained : rounding)) { continue; }
                    report(StoryEvent.Drilled, definition.Resource, 1, body, field);
                    report(StoryEvent.FieldDrained, definition.Resource, drained, body, field);
                    checkResting(definition.Resource, body, resources, field);
                }
            }
        }
    }
}
