using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Fraction">Value ÷ target; can exceed 1 (ring closed and overlapping). 0 when the target is 0.</param>
public sealed record Ring(decimal Value, decimal Target, double Fraction)
{
    public bool Closed => Target > 0 && Value >= Target;
}

public sealed record WeeklyRings(Ring Workouts, Ring Sets, Ring Minutes);

/// <summary>Weekly activity rings (Mon–Sun): workouts, working sets and training minutes.</summary>
public static class ActivityRings
{
    public static WeeklyRings ForWeek(IEnumerable<Workout> workouts, DateOnly today, AppSettings settings, int? workoutsPerWeekGoal = null)
    {
        var week = DateHelpers.StartOfWeek(today);
        var done = workouts.Where(w => w.IsCompleted && DateHelpers.StartOfWeek(w.Date) == week).ToList();
        var sets = done.SelectMany(w => w.AllSets).Count(s => s.CountsForStats);
        var minutes = (decimal)Math.Round(done.Sum(w => ((w.CompletedAt ?? w.StartedAt) - w.StartedAt).TotalMinutes));
        return new WeeklyRings(
            Make(done.Count, workoutsPerWeekGoal ?? settings.WeeklyWorkoutTarget),
            Make(sets, settings.WeeklySetTarget),
            Make(minutes, settings.WeeklyMinuteTarget));
    }

    private static Ring Make(decimal value, decimal target) =>
        new(value, target, target <= 0 ? 0 : Math.Round((double)(value / target), 4));
}
