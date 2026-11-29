using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public static class ConsistencyAnalyzer
{
    public static int WorkoutsInWeek(IEnumerable<Workout> workouts, DateOnly today)
    {
        var week = DateHelpers.StartOfWeek(today);
        return workouts.Count(w => w.IsCompleted && DateHelpers.StartOfWeek(w.Date) == week);
    }

    /// <summary>
    /// Number of consecutive weeks (Mon–Sun) with at least one completed workout.
    /// The current week counts if it already has a workout; if not, the streak is still
    /// alive and counted from last week, because the week isn't over yet.
    /// </summary>
    public static int WeeklyStreak(IEnumerable<Workout> workouts, DateOnly today)
    {
        var weeks = workouts.Where(w => w.IsCompleted)
            .Select(w => DateHelpers.StartOfWeek(w.Date))
            .ToHashSet();
        var cursor = DateHelpers.StartOfWeek(today);
        if (!weeks.Contains(cursor)) cursor = cursor.AddDays(-7);

        var streak = 0;
        while (weeks.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-7);
        }
        return streak;
    }
}
