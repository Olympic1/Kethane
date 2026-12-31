using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;
using Kethane.Modules.Converter;
using Kethane.Modules.Drill;
using Kethane.Modules.Turbine;
using Kethane.Utilities;
using Kethane.Vessels.Scanning;
using UnityEngine;

namespace Kethane.Vessels.Away;

/// <summary>
/// Drills, converters and generators only run while their vessel is loaded. This makes up for the time that it
/// was not, once the player is back.
/// </summary>
public class KethaneAwayWorker : VesselModule
{
    // when the equipment last ran by itself
    [KSPField(isPersistant = true)]
    public double LastWorked;

    // the seconds that still have to be made up for
    [KSPField(isPersistant = true)]
    public double Away;

    // after unpacking, for the vessel to come to rest and the ground to be there
    const float SettleTime = 1;
    float settled;

    // The previous physics step. When time warp ends, the last long step can come together with the new short one.
    float lastStep;

    // On the ground, the equipment waits until the time away has been made up for. Otherwise the drills would change
    // the field first, and what it was like when the player left would be lost.
    internal static bool IsBehind(Vessel vessel)
    {
        if (vessel == null || !vessel.LandedOrSplashed) { return false; }
        // KSP 1.8 and 1.9 have no FindVesselModuleImplementing
        var worker = vessel.vesselModules.OfType<KethaneAwayWorker>().FirstOrDefault();
        return worker != null && (worker.Away > 0 || worker.HasGap(Planetarium.GetUniversalTime() - worker.LastWorked));
    }

    // 0: a new vessel, or one from before this was there
    bool HasGap(double gap)
    {
        return LastWorked > 0 && gap > 1 + 2 * Math.Max(lastStep, TimeWarp.fixedDeltaTime);
    }

    public override Activation GetActivation()
    {
        return Activation.FlightScene | Activation.LoadedVessels;
    }

    void FixedUpdate()
    {
        if (!vessel.loaded || KethaneData.Current == null)
        {
            return;
        }
        double now = Planetarium.GetUniversalTime();
        double gap = now - LastWorked;
        // the equipment is still waiting: this time also counts
        if (HasGap(gap) || Away > 0 && gap > 0 && vessel.LandedOrSplashed)
        {
            Away += gap;
        }
        LastWorked = now;
        lastStep = TimeWarp.fixedDeltaTime;

        settled = vessel.packed ? 0 : settled + Time.fixedDeltaTime;
        if (Away > 0 && settled >= SettleTime)
        {
            double seconds = Away;
            Away = 0;
            CatchUp(seconds);
        }
    }

    void CatchUp(double seconds)
    {
        var changes = new Dictionary<string, double>();
        // again after each test of a field
        for (double left = seconds; left > 0;)
        {
            left = Work(left, changes);
        }
        if (changes.Count > 0)
        {
            ShowChanges(seconds, changes);
        }
    }

    // Adds the changes by resource, and returns the seconds that are left.
    double Work(double seconds, Dictionary<string, double> changes)
    {
        var work = new AwayWork(Planetarium.GetUniversalTime() - seconds);
        foreach (var part in vessel.parts)
        {
            foreach (var module in part.Modules)
            {
                (module as KethaneExtractor)?.AddWork(work);
                (module as KethaneConverter)?.AddWork(work);
                (module as KethaneGenerator)?.AddWork(work);
            }
        }
        if (work.IsEmpty)
        {
            return 0;
        }
        AddPowerSupply(work);
        SetDaylight(work, seconds);
        double left = work.Run(seconds);
        foreach (var change in work.Apply(Planetarium.GetUniversalTime() - left))
        {
            double sum;
            changes.TryGetValue(change.Key, out sum);
            changes[change.Key] = sum + change.Value;
        }
        return left;
    }

    void ShowChanges(double seconds, Dictionary<string, double> changes)
    {
        Log.Info($"{vessel.vesselName} worked for {seconds:F0}s while away: {string.Join(", ", changes.Select(c => $"{c.Key} {c.Value:F1}").ToArray())}");
        var lines = changes.Where(c => c.Key != "ElectricCharge" && Math.Abs(c.Value) >= 0.5)
            .Select(c => Texts.Format("Away_Change", Texts.ResourceName(c.Key), c.Value.ToString("+#,##0;-#,##0"))).ToArray();
        if (lines.Length > 0)
        {
            var time = KSPUtil.PrintDateDeltaCompact(seconds, true, seconds < 3600);
            ScreenMessages.PostScreenMessage(Texts.Format("Away_Worked", vessel.GetDisplayName(), time) + "\n" + string.Join("\n", lines), 10, ScreenMessageStyle.UPPER_CENTER);
        }
    }

    // Only what makes nothing but electric charge, as for scanning vessels
    void AddPowerSupply(AwayWork work)
    {
        double steady = 0;
        foreach (var generator in vessel.FindPartModulesImplementing<ModuleGenerator>())
        {
            if (generator.moduleIsEnabled && (generator.isAlwaysActive || generator.generatorIsActive)
                && KethaneVesselScanner.ProducesOnlyEC(generator.resHandler))
            {
                steady += generator.resHandler.outputResources[0].rate;
            }
        }
        double solar = 0;
        foreach (var panel in vessel.FindPartModulesImplementing<ModuleDeployableSolarPanel>())
        {
            if (panel.resourceName == "ElectricCharge" && panel.deployState == ModuleDeployablePart.DeployState.EXTENDED)
            {
                solar += panel.chargeRate * (panel.isTracking ? 1 : KethaneVesselScanner.FixedPanel);
            }
        }
        var battery = work.GetStore(vessel.rootPart, "ElectricCharge");
        if (steady > 0)
        {
            work.AddProcess().Add(battery, steady, true);
        }
        if (solar > 0)
        {
            work.AddProcess(true).Add(battery, solar * KethaneVesselScanner.SunStrength(vessel, Planetarium.fetch.Sun), true);
        }
    }

    // Day and night on the ground, or the shadow of the body in orbit
    void SetDaylight(AwayWork work, double seconds)
    {
        var sun = Planetarium.fetch.Sun;
        var body = vessel.mainBody;
        if (body == sun)
        {
            return;
        }
        if (!vessel.LandedOrSplashed)
        {
            var orbit = vessel.orbit;
            if (orbit != null && orbit.eccentricity < 1)
            {
                double shadow = Math.Asin(Math.Min(1, body.Radius / orbit.semiMajorAxis));
                work.SetDaylight(0, Math.PI - shadow, 2 * Math.PI / orbit.period, seconds);
            }
            return;
        }

        // the planet, for a moon
        var planet = body;
        while (planet.referenceBody != null && planet.referenceBody != planet && planet.referenceBody != sun)
        {
            planet = planet.referenceBody;
        }
        const double rad = Math.PI / 180;
        double turn = KethaneVesselScanner.TurnRate(body);
        if (planet.orbit != null && planet.orbit.eccentricity < 1)
        {
            turn -= 2 * Math.PI / planet.orbit.period;
        }
        // from noon to sunset, as an angle
        double cos = -Math.Tan(vessel.latitude * rad) * Math.Tan(body.GetLatitude(sun.position) * rad);
        double noon = (vessel.longitude - body.GetLongitude(sun.position)) * rad;
        work.SetDaylight(noon, Math.Acos(Math.Max(-1, Math.Min(1, cos))), turn, seconds);
    }
}
