namespace FitnessTracker.Core.Analysis;

public static class DateHelpers
{
    /// <summary>Monday of the ISO week containing <paramref name="date"/>.</summary>
    public static DateOnly StartOfWeek(DateOnly date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7; // Monday = 0 … Sunday = 6
        return date.AddDays(-offset);
    }
}
