using System;
using Kethane.Utilities;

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

    // in the realistic play style a field below this is dying
    internal const double DeathFill = 0.02;

    // the borders between the kinds of health
    private const double flourishingFill = 0.75;
    private const double stressedFill = 0.3;
    internal const double DormantFill = 0.1;

    // a field that a drill keeps at a border is on the good side of it
    private const double rounding = 1e-6;

    // the time from 10% to 90% full, in seconds; 0 for a field that does not grow
    public double RecoveryTime { get; internal set; }

    // the contents at the last change, and when that was
    internal double LastQuantity { get; private set; }
    internal double LastTime { get; private set; }

    // Drilled to death. Other play styles than the realistic one ignore this, but it is never forgotten: otherwise a
    // short time in another play style would bring the field back.
    internal bool HasDied { get; private set; }

    // the player knows that it is about to die
    internal bool IsWarned { get; set; }

    public bool IsDead
    {
        get { return HasDied && KethaneParameters.CurrentStyle == PlayStyle.Realistic; }
    }

    // the contents now
    public double Quantity
    {
        get
        {
            StartClock();
            return GetQuantity(getTime());
        }
    }

    // from 0 to 1
    public double Fill
    {
        get { return getFill(Quantity); }
    }

    // at the last change: with what the last drill left in it
    internal double LastFill
    {
        get { return getFill(LastQuantity); }
    }

    public FieldHealth Health
    {
        get
        {
            if (IsDead) { return FieldHealth.Dead; }
            var fill = Fill;
            return fill > flourishingFill ? FieldHealth.Flourishing
                : fill >= stressedFill ? FieldHealth.Stable
                : fill >= DormantFill - rounding ? FieldHealth.Stressed
                : FieldHealth.Dormant;
        }
    }

    // after InitialQuantity; isTested is null if that was not stored
    internal void Load(double quantity, double time, bool hasDied, bool? isTested, double testedTime = 0)
    {
        LastQuantity = quantity;
        LastTime = time;
        HasDied = hasDied;
        IsTested = isTested ?? wasDrilled;
        // something is left to do, or the test would never end
        TestedTime = Math.Max(0, Math.Min(TestTime - 1, testedTime));
    }

    // A field without a time (new, or from an older version) starts growing now.
    internal void StartClock()
    {
        if (LastTime <= 0) { LastTime = Math.Max(0, getTime()); }
    }

    internal double GetQuantity(double time)
    {
        if (IsDead) { return 0; }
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

    // it gave something in the last moments
    internal bool IsDrilled
    {
        get { return LastTime > 0 && getTime() - LastTime < 1 + 2 * TimeWarp.fixedDeltaTime; }
    }

    // the next better kind of health and the filling where that begins, false for a field that has nothing to gain
    internal bool GetNextHealth(out FieldHealth health, out double fill)
    {
        var now = Fill;
        health = now < DormantFill - rounding ? FieldHealth.Stressed : now < stressedFill ? FieldHealth.Stable : FieldHealth.Flourishing;
        fill = now < DormantFill - rounding ? DormantFill : now < stressedFill ? stressedFill : flourishingFill;
        return !IsDead && now < flourishingFill;
    }

    // The seconds until it has grown to the given filling, without any drills. Infinity if it never will.
    internal double GetTimeUntil(double target)
    {
        var fill = Fill;
        if (fill >= target) { return 0; }
        if (IsDead || RecoveryTime <= 0 || target >= 1) { return double.PositiveInfinity; }
        double seconds = 0;
        if (fill < minGrowingFill)
        {
            seconds = (Math.Min(target, minGrowingFill) - fill) / getSpeed(fill);
            if (target <= minGrowingFill) { return seconds; }
            fill = minGrowingFill;
        }
        return seconds + Math.Log(target * (1 - fill) / (fill * (1 - target))) / growthRate;
    }

    // the growth per second with the given contents
    internal double GetGrowth(double quantity)
    {
        return RecoveryTime > 0 && !IsDead ? getSpeed(getFill(quantity)) * InitialQuantity : 0;
    }

    // How fast it gives its contents, from 0 to 1: less when there is little pressure left.
    internal double GetPressure(double quantity)
    {
        if (KethaneParameters.CurrentStyle == PlayStyle.Simple) { return 1; }
        var fill = getFill(quantity);
        return fill >= flourishingFill ? 1
            : fill >= stressedFill ? 0.7 + 0.3 * (fill - stressedFill) / (flourishingFill - stressedFill)
            : fill >= DormantFill - rounding ? 0.35 + 0.35 * (fill - DormantFill) / (stressedFill - DormantFill)
            : 0.25;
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
        SetQuantity(quantity, getTime());
    }

    // the contents at a moment in the past
    internal void SetQuantity(double quantity, double time)
    {
        if (IsDead) { return; }
        LastQuantity = Math.Max(0, quantity);
        LastTime = Math.Max(0, time);
    }

    internal void Kill()
    {
        SetQuantity(0);
        HasDied = true;
        // nothing left to find out
        IsTested = true;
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
