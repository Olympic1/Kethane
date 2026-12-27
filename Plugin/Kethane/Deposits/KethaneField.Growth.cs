using System;

namespace Kethane.Deposits;

/// <remarks>
/// The contents over time. A field grows like a living colony: fastest when it is half full, slowly when little is
/// left or when there is no room. Only the last change is stored, the contents at any later moment follow from it.
/// </remarks>
public partial class KethaneField
{
    // the length of a day on Kerbin, for settings in days
    internal const double Day = 6 * 3600;

    // for fields without a setting of their own
    internal const double DefaultRecoveryDays = 80;

    // an emptier field grows as if it is this full, or it would never come back
    private const double minGrowingFill = 0.02;

    // the time from 10% to 90% full, in seconds; 0 for a field that does not grow
    public double RecoveryTime { get; internal set; }

    // the contents at the last change, and when that was
    internal double LastQuantity { get; private set; }
    internal double LastTime { get; private set; }

    // the contents now
    public double Quantity
    {
        get
        {
            StartClock();
            return GetQuantity(getTime());
        }
    }

    internal void Load(double quantity, double time)
    {
        LastQuantity = quantity;
        LastTime = time;
    }

    // A field without a time (new, or from an older version) starts growing now.
    internal void StartClock()
    {
        if (LastTime <= 0) { LastTime = Math.Max(0, getTime()); }
    }

    internal double GetQuantity(double time)
    {
        var seconds = time - LastTime;
        var fill = getFill(LastQuantity);
        if (LastTime <= 0 || seconds <= 0 || RecoveryTime <= 0 || InitialQuantity <= 0 || fill >= 1) { return LastQuantity; }

        // straight up to the least filling that it grows with
        if (fill < minGrowingFill)
        {
            var speed = getSpeed(fill);
            var needed = (minGrowingFill - fill) / speed;
            if (seconds <= needed) { return (fill + speed * seconds) * InitialQuantity; }
            seconds -= needed;
            fill = minGrowingFill;
        }
        return InitialQuantity / (1 + (1 / fill - 1) * Math.Exp(-growthRate * seconds));
    }

    internal double Extract(double amount)
    {
        var quantity = Quantity;
        var taken = Math.Min(quantity, Math.Max(0, amount));
        if (taken > 0) { SetQuantity(quantity - taken); }
        return taken;
    }

    internal void SetQuantity(double quantity)
    {
        LastQuantity = Math.Max(0, quantity);
        LastTime = Math.Max(0, getTime());
    }

    private double growthRate
    {
        get { return Math.Log(81) / RecoveryTime; }
    }

    // the growth of the filling per second
    private double getSpeed(double fill)
    {
        fill = Math.Max(minGrowingFill, Math.Min(1, fill));
        return growthRate * fill * (1 - fill);
    }

    private double getFill(double quantity)
    {
        return InitialQuantity > 0 ? quantity / InitialQuantity : 0;
    }

    private static double getTime()
    {
        return Planetarium.fetch != null ? Planetarium.GetUniversalTime() : 0;
    }
}
