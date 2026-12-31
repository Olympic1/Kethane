using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Utilities;
using UnityEngine;

namespace Kethane.Modules.Drill;

/// <remarks>
/// Where the field is going to with the drills of this vessel, as long as they have enough power and room.
/// </remarks>
public partial class KethaneExtractor
{
    // real seconds between two forecasts
    private const float forecastInterval = 0.5f;
    // the filling between two looks ahead
    private const double forecastStep = 0.005;

    private float nextForecast;

    // a drill that is working in the field
    private struct ForecastDrill
    {
        public double Rate;
        public double MinFill;
    }

    // null if there is nothing to tell
    private string getForecast(KethaneField field, Resource resource)
    {
        if (IsStopped || field.IsDead || field.InitialQuantity <= 0) { return null; }
        if (needsTest(field)) { return getTestForecast(field, resource.Name); }
        // the time would give away what it holds
        if (!field.IsKnown) { return Texts.Get("Drill_Forecast_NotTested"); }

        var drills = new List<ForecastDrill>();
        foreach (var drill in vessel.FindPartModulesImplementing<KethaneExtractor>()) { drill.addForecast(drills, field, resource.Name); }

        var mode = DrillModes.Parse(Mode);
        var canKill = mode.CanKill();
        var target = canKill ? KethaneField.DeathFill : mode.GetMinFill();
        var fill = field.Fill;
        // it first has to recover, or it is about to die
        if (canKill && fill <= Math.Max(target, getMinFill(field, mode) - 0.001)) { return null; }
        double seconds;
        if (!findForecast(field, drills, target, ref fill, out seconds)) { return Texts.Format("Drill_Forecast_Balanced", Math.Min(1, fill).ToString("P0")); }
        return canKill ? Texts.Format("Drill_Forecast_Dies", Texts.Duration(seconds))
            : seconds <= 0 ? Texts.Format("Drill_Forecast_Stays", target.ToString("P0"))
            : Texts.Format("Drill_Forecast_Reaches", target.ToString("P0"), Texts.Duration(seconds));
    }

    // Looks ahead in small steps. True if the field gets to the target, and after how many seconds; otherwise it stops
    // at the filling where it grows as fast as it is drilled.
    private static bool findForecast(KethaneField field, List<ForecastDrill> drills, double target, ref double fill, out double seconds)
    {
        seconds = 0;
        // a drill that follows the growth goes up and down a little
        if (Math.Abs(fill - target) < 0.001)
        {
            fill = target + forecastStep;
            if (getNet(field, drills, fill) <= 0) { return true; }
        }

        var net = getNet(field, drills, fill);
        var direction = Math.Sign(net);
        while (direction != 0 && Math.Sign(net) == direction)
        {
            var next = fill + direction * forecastStep;
            var isReached = (fill - target) * (next - target) <= 0;
            if (isReached) { next = target; }
            seconds += Math.Abs(next - fill) * field.InitialQuantity / Math.Abs(net);
            fill = next;
            if (isReached) { return true; }
            net = getNet(field, drills, fill);
        }
        return false;
    }

    private void addForecast(List<ForecastDrill> drills, KethaneField field, string resourceName)
    {
        if (animator == null || animator.CurrentState != ExtractorState.Deployed || IsStopped) { return; }
        var resource = resources.FirstOrDefault(r => r.Name == resourceName);
        if (resource == null || getField(getBodyResources(resourceName), getCellUnder()) != field) { return; }
        var mode = DrillModes.Parse(Mode);
        drills.Add(new ForecastDrill { Rate = resource.Rate * part.GetSpecialistFactor("DrillSkill", SpecialistBonus) * mode.GetSpeed(), MinFill = mode.GetMinFill() });
    }

    // the change of the contents per second
    private static double getNet(KethaneField field, List<ForecastDrill> drills, double fill)
    {
        var quantity = fill * field.InitialQuantity;
        var pressure = field.GetPressure(quantity);
        return field.GetGrowth(quantity) - drills.Where(d => fill > d.MinFill).Sum(d => d.Rate) * pressure;
    }

    private void updateForecast(KethaneField field, Resource resource)
    {
        if (Time.unscaledTime < nextForecast) { return; }
        nextForecast = Time.unscaledTime + forecastInterval;
        Forecast = getForecast(field, resource);
    }
}
