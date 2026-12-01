using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Previous">The month before (its own Previous is null), for comparisons.</param>
public sealed record MonthSummary(
    int Year,
    int Month,
    int Workouts,
    int Sets,
    decimal VolumeKg,
    TimeSpan Duration,
    IReadOnlyList<PersonalRecordEvent> Records,
    Guid? TopExerciseId,
    MonthSummary? Previous);

public static class MonthlyReview
{
    public static MonthSummary For(IEnumerable<Workout> workouts, IEnumerable<Exercise> exercises, int year, int month) =>
        For(workouts, PersonalRecordAnalyzer.GetRecordEvents(workouts), year, month);

    /// <param name="recordEvents">Precomputed <see cref="PersonalRecordAnalyzer.GetRecordEvents(IEnumerable{Workout})"/> of the same workouts.</param>
    public static MonthSummary For(IEnumerable<Workout> workouts, IReadOnlyList<PersonalRecordEvent> recordEvents, int year, int month)
    {
        var all = workouts.Where(w => w.IsCompleted).ToList();
        var prev = new DateOnly(year, month, 1).AddMonths(-1);
        return Build(all, recordEvents, year, month, Build(all, recordEvents, prev.Year, prev.Month, null));
    }

    private static MonthSummary Build(List<Workout> completed, IReadOnlyList<PersonalRecordEvent> recordEvents, int year, int month, MonthSummary? previous)
    {
        var inMonth = completed.Where(w => w.StartedAt.Year == year && w.StartedAt.Month == month).ToList();
        var sets = inMonth.SelectMany(w => w.Exercises.SelectMany(e => e.Sets.Where(s => s.CountsForStats).Select(s => (e.ExerciseId, s)))).ToList();
        var records = recordEvents
            .Where(r => r.Set.Date.Year == year && r.Set.Date.Month == month)
            .ToList();
        var top = sets.GroupBy(x => x.ExerciseId)
            .OrderByDescending(g => g.Count())
            .Select(g => (Guid?)g.Key)
            .FirstOrDefault();
        var duration = inMonth.Aggregate(TimeSpan.Zero, (t, w) => t + ((w.CompletedAt ?? w.StartedAt) - w.StartedAt));

        return new MonthSummary(year, month, inMonth.Count, sets.Count, sets.Sum(x => x.s.Volume), duration, records, top, previous);
    }
}
