using System;
using System.Collections.Generic;
using GeodesicGrid;
using Kethane.Deposits;
using Kethane.Deposits.Generators;
using Kethane.Modules.Converter;
using Kethane.Utilities;

namespace Kethane.Vessels.Away;

/// <summary>
/// The work of a vessel over a long time, without going through every second: it looks at what limits each
/// process, and jumps to the next moment that something runs out, fills up, or the sun rises or sets.
/// </summary>
internal partial class AwayWork
{
    // Enough for years of days and nights. If it is not, the rest of the time is
    // left out: better too little than too much.
    const int MaxJumps = 100000;
    const double MaxDays = 2500;
    const double MinJump = 0.02;

    readonly List<Store> stores = new List<Store>();
    readonly List<Process> processes = new List<Process>();
    readonly List<Reservoir> reservoirs = new List<Reservoir>();
    // the time that each field still has to be tested
    readonly Dictionary<KethaneField, Store> tests = new Dictionary<KethaneField, Store>();

    bool sun = true;
    double lightTime = double.PositiveInfinity;
    double darkTime;
    double untilChange = double.PositiveInfinity;

    // when the time away began
    readonly double startTime;

    public AwayWork(double startTime)
    {
        this.startTime = startTime;
    }

    public bool IsEmpty { get { return processes.Count == 0; } }

    public Process AddProcess(bool needsSun = false)
    {
        var process = new Process { NeedsSun = needsSun };
        processes.Add(process);
        return process;
    }

    public Store AddStore(string name, double amount, double max, Func<double, double> apply)
    {
        var store = new Store { Name = name, Start = amount, Amount = amount, Max = max, Apply = apply };
        stores.Add(store);
        return store;
    }

    // All the tanks that the first part to ask for it can reach
    public Store GetStore(Part part, string resource)
    {
        var store = stores.Find(s => s.Name == resource);
        if (store == null)
        {
            double amount, space, max;
            part.GetConnectedResourceTotals(resource, out amount, out max, true);
            // not when pulling, the amount is the free space
            part.GetConnectedResourceTotals(resource, out space, out max, false);
            store = AddStore(resource, amount, amount + space, change => -part.RequestResource(resource, -change));
        }
        return store;
    }

    // For deposits without fields. Drills over the same one can be over different
    // cells. The contents are then exactly the same.
    public Store GetDeposit(IBodyResources resources, Cell cell, double quantity)
    {
        return stores.Find(s => s.Name == null && s.Apply != null && s.Start == quantity && s.Max == double.PositiveInfinity)
            ?? AddStore(null, quantity, double.PositiveInfinity, change => -resources.Extract(cell, -change));
    }

    // A drill in a field, that stops at the given filling. The rate is without the
    // pressure of the field.
    public void AddDrill(Process process, KethaneField field, Store store, double rate, double minFill)
    {
        var reservoir = reservoirs.Find(r => r.Field == field);
        if (reservoir == null)
        {
            reservoir = new Reservoir(field, startTime);
            reservoirs.Add(reservoir);
        }
        reservoir.AddDrill(process, store, rate, minFill);
    }

    // Shared by the drills that test the same field. Done gets the seconds that they tested.
    public Store GetTest(KethaneField field, Action<double> done)
    {
        Store store;
        if (!tests.TryGetValue(field, out store))
        {
            store = AddStore(null, field.RemainingTestTime, field.RemainingTestTime, change =>
            {
                done(-change);
                return change;
            });
            tests[field] = store;
        }
        return store;
    }

    readonly Dictionary<HeatSinkAnimator, Store> cooling = new Dictionary<HeatSinkAnimator, Store>();

    // Shared by the converters in a part. Cooling cannot be saved for later.
    public Store GetCooling(HeatSinkAnimator heatsink)
    {
        Store store;
        if (!cooling.TryGetValue(heatsink, out store))
        {
            store = AddStore(null, 0, 0, null);
            AddProcess().Add(store, heatsink.GetMaxCooling(), true);
            cooling[heatsink] = store;
        }
        return store;
    }

    // Angles in radians: how far it is past noon at the end, and the time from
    // noon to sunset. The sun moves with the given speed (per second).
    public void SetDaylight(double pastNoon, double halfDay, double speed, double seconds)
    {
        const double circle = 2 * Math.PI;
        if (speed < 0)
        {
            pastNoon = -pastNoon;
            speed = -speed;
        }
        // for a very long time: fewer but longer days
        speed = Math.Min(speed, circle * MaxDays / seconds);
        double start = pastNoon - speed * seconds;
        // from sunrise
        double angle = (start + halfDay) % circle;
        if (angle < 0)
        {
            angle += circle;
        }
        sun = angle < 2 * halfDay;
        if (halfDay <= 0 || halfDay >= Math.PI || speed * seconds < 1e-9)
        {
            return;
        }
        lightTime = 2 * halfDay / speed;
        darkTime = circle / speed - lightTime;
        untilChange = ((sun ? 2 * halfDay : circle) - angle) / speed;
    }

    // Returns the changes by resource. The work ended at the given time.
    public Dictionary<string, double> Apply(double endTime)
    {
        foreach (var reservoir in reservoirs)
        {
            reservoir.Apply(endTime);
        }
        var changes = new Dictionary<string, double>();
        foreach (var store in stores)
        {
            double change = store.Amount - store.Start;
            if (store.Apply == null || change == 0)
            {
                continue;
            }
            change = store.Apply(change);
            if (store.Name != null)
            {
                changes[store.Name] = change;
            }
        }
        return changes;
    }
}
