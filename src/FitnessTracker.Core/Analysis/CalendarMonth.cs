using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public sealed record CalendarDay(DateOnly Date, bool InMonth, IReadOnlyList<Guid> WorkoutIds);

public static class CalendarMonth
{
    /// <summary>
    /// The days of a month view: whole Monday–Sunday weeks covering the month, each with the ids
    /// of the completed workouts on that day (in start order).
    /// </summary>
    public static IReadOnlyList<CalendarDay> Build(IEnumerable<Workout> workouts, int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        var start = DateHelpers.StartOfWeek(first);
        var end = DateHelpers.StartOfWeek(last).AddDays(6);

        var byDay = workouts.Where(w => w.IsCompleted && w.Date >= start && w.Date <= end)
            .OrderBy(w => w.StartedAt)
            .GroupBy(w => w.Date)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Guid>)g.Select(w => w.Id).ToList());

        var days = new List<CalendarDay>();
        for (var d = start; d <= end; d = d.AddDays(1))
            days.Add(new CalendarDay(d, d.Month == month, byDay.GetValueOrDefault(d) ?? []));
        return days;
    }
}
