namespace FitnessTracker.Core.Analysis;

/// <summary>Straight-line trend through dated values (least squares).</summary>
public sealed record TrendLine(DateOnly Origin, decimal Intercept, decimal SlopePerDay)
{
    /// <summary>Average change per month (30.44 days).</summary>
    public decimal PerMonth => SlopePerDay * 30.44m;

    public decimal ValueAt(DateOnly date) => Intercept + SlopePerDay * (date.DayNumber - Origin.DayNumber);
}

public static class Trend
{
    /// <summary>Null with fewer than 3 points or when the points span less than a week.</summary>
    public static TrendLine? Fit(IReadOnlyList<(DateOnly Date, decimal Value)> points)
    {
        if (points.Count < 3) return null;
        var origin = points.Min(p => p.Date);
        var span = points.Max(p => p.Date).DayNumber - origin.DayNumber;
        if (span < 7) return null;

        var xs = points.Select(p => (double)(p.Date.DayNumber - origin.DayNumber)).ToArray();
        var ys = points.Select(p => (double)p.Value).ToArray();
        var mx = xs.Average();
        var my = ys.Average();
        var sxx = xs.Sum(x => (x - mx) * (x - mx));
        if (sxx == 0) return null;
        var sxy = xs.Zip(ys, (x, y) => (x - mx) * (y - my)).Sum();
        var slope = sxy / sxx;
        return new TrendLine(origin, (decimal)(my - slope * mx), (decimal)slope);
    }
}
