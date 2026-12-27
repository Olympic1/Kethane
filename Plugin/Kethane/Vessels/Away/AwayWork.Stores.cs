using System;
using System.Collections.Generic;

namespace Kethane.Vessels.Away;

/// <remarks>
/// What the work is made of: stores, and processes that use or fill them.
/// </remarks>
internal partial class AwayWork
{
    internal class Store
    {
        public string Name;
        public double Start;
        public double Amount;
        public double Max;
        // how fast its users and makers may run, from 0 to 1, when it is empty or full
        public double EmptyLimit;
        public double FullLimit = 1;
        public double Net;
        // puts the change in the game, and returns what really changed
        public Func<double, double> Apply;

        double Margin { get { return 1e-9 * Math.Max(1, Start); } }
        public bool IsEmpty { get { return Amount <= Margin; } }
        public bool IsFull { get { return Amount >= Max - Margin; } }
    }

    internal class Flow
    {
        public Store Store;
        // per second, negative for what is used
        public double Rate;
        // does not hold up the process: more than fits is lost
        public bool Optional;
    }

    internal class Process
    {
        public readonly List<Flow> Flows = new List<Flow>();
        public bool NeedsSun;
        public double Speed;

        public void Add(Store store, double rate, bool optional = false)
        {
            if (rate != 0)
            {
                AddFlow(store, rate, optional);
            }
        }

        // for a rate that changes on the way
        public Flow AddFlow(Store store, double rate, bool optional)
        {
            var flow = new Flow { Store = store, Rate = rate, Optional = optional };
            Flows.Add(flow);
            return flow;
        }

        // the speed that all stores allow, leaving out one side of one of them
        public double GetSpeed(bool sun, Store except, bool exceptFull)
        {
            double speed = NeedsSun && !sun ? 0 : 1;
            for (int i = 0; i < Flows.Count; i++)
            {
                var flow = Flows[i];
                bool full = flow.Rate > 0;
                if (flow.Optional || flow.Store == except && full == exceptFull)
                {
                    continue;
                }
                speed = Math.Min(speed, full ? flow.Store.FullLimit : flow.Store.EmptyLimit);
            }
            return speed;
        }
    }
}
