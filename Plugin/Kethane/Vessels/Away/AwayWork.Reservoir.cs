using System;
using System.Collections.Generic;
using System.Linq;
using Kethane.Deposits;

namespace Kethane.Vessels.Away;

/// <remarks>
/// The fields: they grow, and give less when they get empty.
/// </remarks>
internal partial class AwayWork
{
    /// <summary>
    /// One field with all the drills in it. Each filling that some of the drills stop at has a store, with what is
    /// above it. These stores all lose what any of the drills takes.
    /// </summary>
    internal class Reservoir
    {
        // the filling that may change before the rates are calculated again
        const double Step = 0.005;
        // rounding errors
        const double Margin = 1e-6;

        class Drill
        {
            public Process Process;
            public double Rate;
            public double MinFill;
            public readonly List<Flow> Taken = new List<Flow>();
            public Flow Stored;
        }

        class Level
        {
            public double MinFill;
            public Store Store;
            public Flow Growth;
        }

        public readonly KethaneField Field;

        readonly List<Drill> drills = new List<Drill>();
        readonly List<Level> levels = new List<Level>();
        double quantity;
        double taken;
        double growth;
        double net;
        // Someone else may have been drilling here after this vessel was left. Its
        // growth until then is already in the contents.
        double untilGrowth;

        double Size { get { return Field.InitialQuantity; } }

        public Reservoir(KethaneField field, double startTime)
        {
            Field = field;
            field.StartClock();
            quantity = field.GetQuantity(Math.Max(startTime, field.LastTime));
            untilGrowth = Math.Max(0, field.LastTime - startTime);
        }

        public void AddDrill(Process process, Store store, double rate, double minFill)
        {
            drills.Add(new Drill { Process = process, Rate = rate, MinFill = minFill, Stored = process.AddFlow(store, rate, false) });
        }

        public void Connect(AwayWork work)
        {
            var growing = work.AddProcess();
            foreach (var minFill in drills.Select(d => d.MinFill).Distinct())
            {
                var store = work.AddStore(null, 0, double.PositiveInfinity, null);
                levels.Add(new Level { MinFill = minFill, Store = store, Growth = growing.AddFlow(store, 0, true) });
                foreach (var drill in drills)
                {
                    // only its own level can stop a drill
                    drill.Taken.Add(drill.Process.AddFlow(store, -drill.Rate, drill.MinFill != minFill));
                }
            }
            SetStores();
        }

        void SetStores()
        {
            foreach (var level in levels)
            {
                level.Store.Amount = Math.Max(0, quantity - level.MinFill * Size);
            }
        }

        public void SetRates()
        {
            growth = untilGrowth > 0 ? 0 : Field.GetGrowth(quantity);
            foreach (var level in levels)
            {
                // below its level, a drill waits
                level.Growth.Rate = quantity >= (level.MinFill - Margin) * Size ? growth : 0;
            }
            var pressure = Field.GetPressure(quantity);
            foreach (var drill in drills)
            {
                drill.Stored.Rate = drill.Rate * pressure;
                foreach (var flow in drill.Taken)
                {
                    flow.Rate = -drill.Rate * pressure;
                }
            }
        }

        public double GetMaxJump()
        {
            net = growth - drills.Sum(d => d.Stored.Rate * d.Process.Speed);
            var jump = untilGrowth > 0 ? untilGrowth : double.PositiveInfinity;
            // in balance, or full
            if (Math.Abs(net) < 1e-7 * drills.Sum(d => d.Rate)) { return jump; }
            return Math.Min(jump, Math.Min(Step * Size / Math.Abs(net), Field.RecoveryTime > 0 ? Field.RecoveryTime / 100 : jump));
        }

        public void Advance(double seconds)
        {
            taken += (growth - net) * seconds;
            quantity = Math.Max(0, Math.Min(Math.Max(Size, quantity), quantity + net * seconds));
            foreach (var level in levels)
            {
                if (Math.Abs(quantity - level.MinFill * Size) < Margin * Size) { quantity = level.MinFill * Size; }
            }
            untilGrowth = Math.Max(0, untilGrowth - seconds);
            SetStores();
        }

        public void Apply(double endTime)
        {
            // otherwise the field knows best how it has grown
            if (taken > 0) { Field.SetQuantity(quantity, Math.Max(endTime, Field.LastTime)); }
        }
    }
}
