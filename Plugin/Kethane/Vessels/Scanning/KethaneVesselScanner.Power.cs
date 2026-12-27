using UnityEngine;

namespace Kethane.Vessels.Scanning;

/// <remarks>
/// Batteries, generators and solar panels, also of a vessel that is not loaded.
/// </remarks>
public partial class KethaneVesselScanner
{
    void FindBatteries()
    {
        batteryList.Clear();
        batterySource = vessel.loaded ? null : vessel.protoVessel;
        if (vessel.loaded)
        {
            foreach (var p in vessel.parts)
            {
                var res = p.Resources.Get(ElectricCharge);
                if (res != null)
                {
                    batteryList.Add(new KethaneBattery(res));
                }
            }
        }
        else
        {
            foreach (var p in vessel.protoVessel.protoPartSnapshots)
            {
                foreach (var res in p.resources)
                {
                    if (res.resourceName == ElectricCharge)
                    {
                        batteryList.Add(new KethaneProtoBattery(res));
                    }
                }
            }
            FindSolarPanels();
            FindFieldsOfView();
        }
    }

    // Really don't want to deal with anything that consumes resources to
    // create EC or that produces anything other than EC (better to pretend
    // those modules simply shut down than to break how they work)
    internal static bool ProducesOnlyEC(ModuleResourceHandler resHandler)
    {
        return resHandler.inputResources.Count == 0
            && resHandler.outputResources.Count == 1
            && resHandler.outputResources[0].name == ElectricCharge;
    }

    void FindGenerators()
    {
        var generators = vessel.FindPartModulesImplementing<ModuleGenerator>();
        generatorEC = 0;
        for (int i = generators.Count; i-- > 0;)
        {
            var gen = generators[i];
            var resHandler = gen.resHandler;
            bool active = (gen.moduleIsEnabled
                           && (gen.isAlwaysActive || gen.generatorIsActive));
            if (active && ProducesOnlyEC(resHandler))
            {
                generatorEC += resHandler.outputResources[0].rate;
            }
        }
    }

    // The solar panels of an unloaded vessel, from what was saved. Not what
    // they gave when the vessel was left: it may have been in the shadow then.
    void FindSolarPanels()
    {
        solarEC = 0;
        foreach (var p in vessel.protoVessel.protoPartSnapshots)
        {
            var prefab = p.partInfo != null ? p.partInfo.partPrefab : null;
            if (prefab == null)
            {
                continue;
            }
            // the saved modules are in the order of the part's own modules
            for (int i = 0; i < p.modules.Count && i < prefab.Modules.Count; i++)
            {
                var panel = prefab.Modules[i] as ModuleDeployableSolarPanel;
                if (panel == null || panel.resourceName != ElectricCharge
                    || p.modules[i].moduleName != panel.moduleName
                    || p.modules[i].moduleValues.GetValue("deployState") != "EXTENDED")
                {
                    continue;
                }
                solarEC += panel.chargeRate * (panel.isTracking ? 1 : FixedPanel);
            }
        }
    }

    // Strength of the sunlight, compared with the home world
    internal static double SunStrength(Vessel vessel, CelestialBody sun)
    {
        // the home world, or the planet it is a moon of
        var home = Planetarium.fetch.Home;
        while (home.referenceBody != null && home.referenceBody != home
               && home.referenceBody != sun)
        {
            home = home.referenceBody;
        }
        double distance = (sun.position - vessel.transform.position).magnitude;
        if (home.orbit == null || distance <= 0)
        {
            return 0;
        }
        double ratio = home.orbit.semiMajorAxis / distance;
        return ratio * ratio;
    }

    double DrawEC(double amount)
    {
        // The batteries are drained directly (also on unloaded vessels) and
        // not through Part.RequestResource, which handles the cheat itself.
        if (CheatOptions.InfiniteElectricity)
        {
            return amount;
        }
        double availEC = 0;
        for (int i = batteryList.Count; i-- > 0;)
        {
            if (batteryList[i].flowState)
            {
                availEC += batteryList[i].amount;
            }
        }
        if (amount >= availEC)
        {
            amount = availEC;
            if (availEC > 0)
            {
                for (int i = batteryList.Count; i-- > 0;)
                {
                    // locked batteries keep their charge
                    if (batteryList[i].flowState)
                    {
                        batteryList[i].amount = 0;
                    }
                }
            }
        }
        else
        {
            for (int i = batteryList.Count; i-- > 0;)
            {
                var bat = batteryList[i];
                if (bat.flowState)
                {
                    double bamt = bat.amount;
                    double amt = amount * bamt / availEC;
                    if (amt > bamt)
                    {
                        amt = bamt;
                    }
                    bat.amount = bamt - amt;
                }
            }
        }
        return amount;
    }

    double PushEC(double amount)
    {
        double availEC = 0;
        for (int i = batteryList.Count; i-- > 0;)
        {
            if (batteryList[i].flowState)
            {
                availEC += batteryList[i].maxAmount - batteryList[i].amount;
            }
        }
        if (amount >= availEC)
        {
            amount = availEC;
            if (availEC > 0)
            {
                for (int i = batteryList.Count; i-- > 0;)
                {
                    // locked batteries are not charged
                    if (batteryList[i].flowState)
                    {
                        batteryList[i].amount = batteryList[i].maxAmount;
                    }
                }
            }
        }
        else
        {
            for (int i = batteryList.Count; i-- > 0;)
            {
                var bat = batteryList[i];
                if (bat.flowState)
                {
                    double bamt = bat.amount;
                    double max = bat.maxAmount - bamt;
                    double amt = amount * max / availEC;
                    if (amt > max)
                    {
                        amt = max;
                    }
                    bat.amount = bamt + amt;
                }
            }
        }
        return amount;
    }

    void RunGenerators()
    {
        PushEC(generatorEC * TimeWarp.fixedDeltaTime);
    }

    void RunSolarPanels()
    {
        float distance = float.MaxValue;
        var target = Planetarium.fetch.Sun;
        var tgtScaled = target.scaledBody.transform;
        var pos = ScaledSpace.LocalToScaledSpace(vessel.transform.position);
        var tgt = ScaledSpace.LocalToScaledSpace(target.transform.position);
        Ray ray = new Ray(pos, (tgt - pos).normalized);
        RaycastHit hit;
        if (!Physics.Raycast(ray, out hit, distance, planetLayerMask)
            || hit.transform == tgtScaled)
        {
            PushEC(solarEC * SunStrength(vessel, target) * TimeWarp.fixedDeltaTime);
        }
    }
}
