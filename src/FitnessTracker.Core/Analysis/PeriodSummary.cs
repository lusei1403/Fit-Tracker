using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Records">Exercise sessions in the range that set at least one personal record.</param>
/// <param name="Previous">The equally long period right before (null for "all time").</param>
public sealed record PeriodStats(
    int Workouts, int Sets, decimal VolumeKg, int Records, TimeSpan AverageDuration, PeriodStats? Previous);

public sealed record RegionShare(BodyRegion Region, int Sets, decimal Percent);

public static class PeriodSummary
{
    public static PeriodStats For(IReadOnlyList<Workout> workouts, TimeRange range, DateOnly today) =>
        For(workouts, PersonalRecordAnalyzer.GetRecordEvents(workouts), range, today);

    /// <param name="events">Precomputed record events of the same workouts.</param>
    public static PeriodStats For(IReadOnlyList<Workout> workouts, IReadOnlyList<PersonalRecordEvent> events, TimeRange range, DateOnly today)
    {
        var from = TimeRanges.From(range, today);
        if (from is not { } f) return Build(workouts, events, DateOnly.MinValue, today, null);
        var length = today.DayNumber - f.DayNumber;
        var previous = Build(workouts, events, f.AddDays(-length), f.AddDays(-1), null);
        return Build(workouts, events, f, today, previous);
    }

    private static PeriodStats Build(IReadOnlyList<Workout> workouts, IReadOnlyList<PersonalRecordEvent> events, DateOnly from, DateOnly to, PeriodStats? previous)
    {
        var inRange = workouts.Where(w => w.IsCompleted && w.Date >= from && w.Date <= to).ToList();
        var sets = inRange.SelectMany(w => w.AllSets).Where(s => s.CountsForStats).ToList();
        var records = events.Where(e => e.Set.Date >= from && e.Set.Date <= to).Select(e => (e.ExerciseId, e.Set.WorkoutId)).Distinct().Count();
        var avg = inRange.Count == 0 ? TimeSpan.Zero
            : TimeSpan.FromMinutes(inRange.Average(w => ((w.CompletedAt ?? w.StartedAt) - w.StartedAt).TotalMinutes));
        return new PeriodStats(inRange.Count, sets.Count, sets.Sum(s => s.Volume), records, avg, previous);
    }

    /// <summary>Share of working sets per body region in the range (regions without sets are left out).</summary>
    public static IReadOnlyList<RegionShare> RegionShares(IEnumerable<Workout> workouts, IEnumerable<Exercise> exercises, TimeRange range, DateOnly today)
    {
        var from = TimeRanges.From(range, today);
        var muscleOf = exercises.ToDictionary(e => e.Id, e => e.MuscleGroup);
        var counts = new Dictionary<BodyRegion, decimal>();
        foreach (var w in workouts.Where(w => w.IsCompleted && (from is null || w.Date >= from) && w.Date <= today))
        foreach (var we in w.Exercises)
        {
            if (!muscleOf.TryGetValue(we.ExerciseId, out var m)) continue;
            var n = we.Sets.Count(s => s.CountsForStats);
            var regions = MuscleOverview.RegionsOf(m);
            foreach (var r in regions) counts[r] = counts.GetValueOrDefault(r) + (decimal)n / regions.Count;
        }
        var total = counts.Values.Sum();
        if (total == 0) return [];
        return counts.Where(kv => kv.Value > 0)
            .OrderByDescending(kv => kv.Value)
            .Select(kv => new RegionShare(kv.Key, (int)Math.Round(kv.Value), Math.Round(kv.Value / total * 100m, 1)))
            .ToList();
    }
}
