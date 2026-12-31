using System;
using System.Linq;

namespace Kethane.Vessels.Away;

/// <remarks>
/// Finds the speed of each process, and goes through the time.
/// </remarks>
internal partial class AwayWork
{
    // Returns the seconds that are left. It stops when a field has been tested: the drills then get other work.
    public double Run(double seconds)
    {
        foreach (var reservoir in reservoirs)
        {
            reservoir.Connect(this);
        }
        for (int i = 0; i < MaxJumps && seconds > 0; i++)
        {
            foreach (var reservoir in reservoirs)
            {
                reservoir.SetRates();
            }
            FindSpeeds();
            double jump = Math.Min(seconds, untilChange);
            foreach (var store in stores)
            {
                if (store.Net < 0 && !store.IsEmpty)
                {
                    jump = Math.Min(jump, Math.Max(MinJump, store.Amount / -store.Net));
                }
                else if (store.Net > 0 && !store.IsFull)
                {
                    jump = Math.Min(jump, Math.Max(MinJump, (store.Max - store.Amount) / store.Net));
                }
            }
            foreach (var reservoir in reservoirs)
            {
                jump = Math.Min(jump, Math.Max(MinJump, reservoir.GetMaxJump()));
            }
            foreach (var store in stores)
            {
                store.Amount = Math.Max(0, Math.Min(store.Max, store.Amount + store.Net * jump));
            }
            foreach (var reservoir in reservoirs)
            {
                reservoir.Advance(jump);
            }
            seconds -= jump;
            untilChange -= jump;
            if (untilChange <= 0)
            {
                sun = !sun;
                untilChange = sun ? lightTime : darkTime;
            }
            if (tests.Values.Any(t => t.IsEmpty))
            {
                return Math.Max(0, seconds);
            }
        }
        return 0;
    }

    void FindSpeeds()
    {
        foreach (var store in stores)
        {
            // Those of the last time are a good start. An empty store starts
            // at 0: a drill and a generator that need each other do not start
            // with nothing.
            if (!store.IsEmpty)
            {
                store.EmptyLimit = 1;
            }
            if (!store.IsFull)
            {
                store.FullLimit = 1;
            }
        }
        // Each limit depends on the others, so go around until they agree. Smaller
        // steps keep them from chasing each other. If that takes too long, only
        // go down: slower than needed, but never more than there is.
        for (int i = 0; i < 400; i++)
        {
            double step = i < 100 ? 0.5 : 0.2;
            bool onlyDown = i >= 200;
            double change = 0;
            foreach (var store in stores)
            {
                if (store.IsEmpty)
                {
                    store.EmptyLimit = Approach(store.EmptyLimit, FindLimit(store, false), step, onlyDown, ref change);
                }
                if (store.IsFull)
                {
                    store.FullLimit = Approach(store.FullLimit, FindLimit(store, true), step, onlyDown, ref change);
                }
            }
            if (change < 1e-9)
            {
                break;
            }
        }

        foreach (var store in stores)
        {
            store.Net = 0;
        }
        foreach (var process in processes)
        {
            process.Speed = process.GetSpeed(sun, null, false);
            foreach (var flow in process.Flows)
            {
                flow.Store.Net += flow.Rate * process.Speed;
            }
        }
        // in balance: don't let rounding errors look like a change
        foreach (var process in processes)
        {
            foreach (var flow in process.Flows)
            {
                if (Math.Abs(flow.Store.Net) < 1e-7 * Math.Abs(flow.Rate))
                {
                    flow.Store.Net = 0;
                }
            }
        }
    }

    static double Approach(double limit, double target, double step, bool onlyDown, ref double change)
    {
        if (onlyDown)
        {
            target = Math.Min(limit, target);
            step = 1;
        }
        change = Math.Max(change, Math.Abs(target - limit));
        return limit + (target - limit) * step;
    }

    // The speed at which the users of an empty store use no more than comes in,
    // or the makers of a full one make no more than goes out. Those that are
    // already slower for another reason leave more for the others.
    double FindLimit(Store store, bool full)
    {
        double available = 0;
        foreach (var process in processes)
        {
            foreach (var flow in process.Flows)
            {
                if (flow.Store != store)
                {
                    continue;
                }
                if (flow.Rate > 0 != full)
                {
                    available += Math.Abs(flow.Rate) * process.GetSpeed(sun, null, false);
                }
                else if (flow.Optional)
                {
                    available -= Math.Abs(flow.Rate) * process.GetSpeed(sun, null, false);
                }
            }
        }
        available = Math.Max(0, available);

        double limit = 0;
        while (true)
        {
            double slower = 0;
            double rates = 0;
            foreach (var process in processes)
            {
                foreach (var flow in process.Flows)
                {
                    if (flow.Store != store || flow.Optional || flow.Rate > 0 != full)
                    {
                        continue;
                    }
                    double speed = process.GetSpeed(sun, store, full);
                    if (speed <= limit)
                    {
                        slower += Math.Abs(flow.Rate) * speed;
                    }
                    else
                    {
                        rates += Math.Abs(flow.Rate);
                    }
                }
            }
            if (rates <= 0)
            {
                return 1;
            }
            double next = Math.Max(0, (available - slower) / rates);
            if (next <= limit * (1 + 1e-12))
            {
                return Math.Min(1, next);
            }
            limit = next;
        }
    }
}
