namespace FitnessTracker.Core.Analysis;

public enum TimeRange
{
    Weeks4,
    Months3,
    Months6,
    Year1,
    All,
}

public static class TimeRanges
{
    /// <summary>First day included in the range, or null for all time.</summary>
    public static DateOnly? From(TimeRange range, DateOnly today) => range switch
    {
        TimeRange.Weeks4 => today.AddDays(-28),
        TimeRange.Months3 => today.AddMonths(-3),
        TimeRange.Months6 => today.AddMonths(-6),
        TimeRange.Year1 => today.AddYears(-1),
        _ => null,
    };
}
