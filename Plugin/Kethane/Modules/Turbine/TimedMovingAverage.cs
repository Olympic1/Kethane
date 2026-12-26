using System;
using System.Collections.Generic;

namespace Kethane.Modules.Turbine
{
    internal class TimedMovingAverage
    {
        private struct TimedValue
        {
            public readonly double Time;
            public readonly double Value;
            public TimedValue(double time, double value)
            {
                Time = time;
                Value = value;
            }
        }

        // oldest first; together they cover at least the interval
        private readonly Queue<TimedValue> values = new Queue<TimedValue>();
        private readonly double interval;
        private double totalTime;

        public TimedMovingAverage(double interval, double initialValue = 0)
        {
            this.interval = interval;
            Update(interval, initialValue);
        }

        public void Update(double time, double value)
        {
            values.Enqueue(new TimedValue(time, value));
            totalTime += time;
            // drop everything that is completely older than the interval
            while (values.Count > 1 && totalTime - values.Peek().Time >= interval)
            {
                totalTime -= values.Dequeue().Time;
            }
        }

        public double Average
        {
            get
            {
                // the oldest value only counts for the part inside the interval
                double excess = totalTime - interval;
                double sum = 0;
                foreach (var entry in values)
                {
                    sum += entry.Value * (entry.Time - excess);
                    excess = 0;
                }
                return sum / interval;
            }
        }
    }
}
