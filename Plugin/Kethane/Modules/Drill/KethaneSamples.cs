using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Utilities;

namespace Kethane.Modules.Drill;

/// <summary>
/// The samples of gas that a drill takes, as a normal science experiment. There is one for each kind of field on each
/// body: KSP has a place for a biome, which holds the kind of field instead.
/// </summary>
internal static class KethaneSamples
{
    // of the EXPERIMENT_DEFINITION in Resources/Kethane.cfg
    private const string experimentId = "kethaneSample";
    private const string resourceName = "Kethane";

    // a drill on the seabed also counts as landed
    private const ExperimentSituations situation = ExperimentSituations.SrfLanded;

    // the part of the value that arrives when it is transmitted
    private const float transmitValue = 0.4f;

    public static bool CanTakeFrom(string resource, KethaneField field)
    {
        return resource == resourceName && field != null && !field.IsDead;
    }

    // KSP does not know our kinds of field, so this names the sample itself.
    public static ScienceData Take(IFieldResources fields, KethaneField field, CelestialBody body)
    {
        var experiment = ResearchAndDevelopment.GetExperiment(experimentId);
        if (experiment == null) { return null; }
        var type = field.Type ?? "";
        var subject = ResearchAndDevelopment.GetExperimentSubject(experiment, situation, body, type, type);
        subject.title = getTitle(experiment, fields, field, body);
        return new ScienceData(experiment.baseValue * subject.dataScale, transmitValue, 0, subject.id, subject.title, false, 0);
    }

    // the same as KSP makes of it
    public static string GetSubjectId(KethaneField field, CelestialBody body)
    {
        return experimentId + "@" + body.name + situation + (field.Type ?? "").Replace(" ", "");
    }

    // After a game has been loaded, KSP shows the internal name of the kind of field.
    public static void NameSubjects(KethaneData data)
    {
        var experiment = ResearchAndDevelopment.GetExperiment(experimentId);
        var all = ResearchAndDevelopment.GetSubjects();
        if (experiment == null || all == null) { return; }
        var subjects = all.Where(s => s.id.StartsWith(experimentId + "@", StringComparison.Ordinal)).ToDictionary(s => s.id);
        if (subjects.Count == 0) { return; }

        foreach (var body in FlightGlobals.Bodies)
        {
            // most bodies have none
            if (!subjects.Keys.Any(id => id.StartsWith(experimentId + "@" + body.name + situation, StringComparison.Ordinal))) { continue; }
            var bodyData = data.GetBodyData(resourceName, body);
            var fields = bodyData != null ? bodyData.Resources as IFieldResources : null;
            if (fields == null) { continue; }
            foreach (var field in fields.Fields)
            {
                ScienceSubject subject;
                if (subjects.TryGetValue(GetSubjectId(field, body), out subject)) { subject.title = getTitle(experiment, fields, field, body); }
            }
        }
    }

    private static string getTitle(ScienceExperiment experiment, IFieldResources fields, KethaneField field, CelestialBody body)
    {
        var name = Texts.BodyInText(body);
        var type = fields.GetTypeTitle(field);
        return type != null ? Texts.Format("Sample_Title", experiment.experimentTitle, name, type)
            : Texts.Format("Sample_TitleNoType", experiment.experimentTitle, name);
    }
}
