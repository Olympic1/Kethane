using System;
using Kethane.Utilities;

namespace Kethane.Deposits;

/// <remarks>
/// What the player knows about the contents. A scan only gives an estimate, except in the simple play style.
/// </remarks>
public partial class KethaneField
{
    // the highest estimate compared to the lowest
    private const double estimateWidth = 2.5;

    // the lowest estimate, compared to the real contents
    private const double minEstimate = 0.45;
    private const double maxEstimate = 0.95;

    // It is known what it really holds. Kept in every play style, for when the player changes it.
    internal bool IsTested { get; private set; }

    // the seconds that a test takes, for a drill without an engineer
    internal const double TestTime = 3600;

    // how much of that has been done
    internal double TestedTime { get; private set; }

    // Not for a field that is known because it was drilled in an older version, or because it died. After loading, one
    // second is missing.
    internal bool HasFinishedTest
    {
        get { return IsTested && TestedTime >= TestTime - 1; }
    }

    internal double RemainingTestTime
    {
        get { return TestTime - TestedTime; }
    }

    // true if this was the last part of the test
    internal bool AddTestTime(double seconds)
    {
        if (IsTested) { return false; }
        TestedTime = Math.Min(TestTime, TestedTime + Math.Max(0, seconds));
        // a rounding error
        IsTested = RemainingTestTime < 0.001;
        return IsTested;
    }

    public bool IsKnown
    {
        get { return IsTested || KethaneParameters.CurrentStyle == PlayStyle.Simple; }
    }

    // The range that the contents are in. Follows from the field, so that it is the same every time.
    internal void GetEstimate(double quantity, out double low, out double high)
    {
        low = quantity * estimateFactor;
        high = low * estimateWidth;
        low = round(low, Math.Floor);
        high = round(high, Math.Ceiling);
    }

    // For the order of a list and the colors of the map, which would otherwise give away the real contents.
    internal double GetKnownQuantity(double quantity)
    {
        return IsKnown ? quantity : quantity * estimateFactor * (1 + estimateWidth) / 2;
    }

    // An older version did not store whether a field was tested: then it is, if it has been drilled.
    private bool wasDrilled
    {
        get { return HasDied || LastQuantity < InitialQuantity * (1 - rounding); }
    }

    private double estimateFactor
    {
        get
        {
            if (factor == null)
            {
                var random = new System.Random(InitialQuantity.GetHashCode() ^ NameIndex);
                factor = minEstimate + (maxEstimate - minEstimate) * random.NextDouble();
            }
            return factor.Value;
        }
    }

    private double? factor;

    // to two digits
    private static double round(double value, Func<double, double> direction)
    {
        if (value <= 0) { return 0; }
        var unit = Math.Max(1, Math.Pow(10, Math.Floor(Math.Log10(value)) - 1));
        return direction(value / unit) * unit;
    }
}
