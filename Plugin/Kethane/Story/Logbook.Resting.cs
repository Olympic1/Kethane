using System;
using System.Linq;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Modules.Converter;
using Kethane.Modules.Drill;
using Kethane.Windows.Map;

namespace Kethane.Story;

/// <remarks>
/// How long a field has been left alone. The size of the field and what was taken out make no difference.
/// </remarks>
public partial class Logbook
{
    private void checkResting(string resource, CelestialBody body, IFieldResources fields, KethaneField field)
    {
        // nothing has grown back
        if (field.Fill <= field.LastFill) { return; }
        var seconds = Planetarium.GetUniversalTime() - field.LastTime;
        var fact = GetFact(StoryEvent.FieldRested, resource);
        // whole days, so that the vessels are not searched all the time
        if (Math.Floor(seconds / KethaneField.Day) <= (fact != null ? fact.Amount : 0)) { return; }

        seconds -= getUnloadedWork(resource, body, fields, field);
        var days = Math.Floor(seconds / KethaneField.Day);
        if (days >= 1) { report(StoryEvent.FieldRested, resource, days, body, field); }
    }

    // The seconds that the drills keep working after the player has left, until the tanks are full. The field only
    // hears about it when the player is back.
    private static double getUnloadedWork(string resource, CelestialBody body, IFieldResources fields, KethaneField field)
    {
        return FlightGlobals.Vessels
            .Where(v => !v.loaded && v.LandedOrSplashed && v.mainBody == body && v.protoVessel != null)
            .Where(v => fields.GetField(MapOverlay.GetCellUnder(body, v.latitude, v.longitude)) == field)
            .Select(v => getUnloadedWork(v.protoVessel, resource)).DefaultIfEmpty(0).Max();
    }

    private static double getUnloadedWork(ProtoVessel vessel, string resource)
    {
        double rate = 0, room = 0;
        foreach (var part in vessel.protoPartSnapshots)
        {
            room += part.resources.Where(r => r.resourceName == resource).Sum(r => r.maxAmount - r.amount);
            if (part.modules.Any(m => isOn(m, nameof(KethaneConverter), "IsEnabled"))) { room = double.PositiveInfinity; }
            if (isDrilling(part)) { rate += getRate(part, resource); }
        }
        return rate > 0 ? room / rate : 0;
    }

    private static bool isDrilling(ProtoPartSnapshot part)
    {
        return part.modules.Any(m => m.moduleName == nameof(KethaneExtractor)) && !part.modules.Any(m => isOn(m, nameof(KethaneExtractor), "IsStopped"))
            && part.modules.Any(m => m.moduleName == nameof(KethaneDrillAnimator) && m.moduleValues.GetValue("State") == ExtractorState.Deployed.ToString()
                || isOn(m, nameof(KethaneDrillAnimatorLegacy), "ArmWantToGoDown"));
    }

    private static bool isOn(ProtoPartModuleSnapshot module, string name, string value)
    {
        return module.moduleName == name && module.moduleValues.GetValue(value) == bool.TrueString;
    }

    private static double getRate(ProtoPartSnapshot part, string resource)
    {
        var prefab = part.partInfo != null ? part.partInfo.partPrefab : null;
        var drill = prefab != null ? prefab.FindModuleImplementing<KethaneExtractor>() : null;
        return drill != null ? drill.GetRate(resource) : 0;
    }
}
