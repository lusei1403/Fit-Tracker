using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <summary>All sets of one exercise within one (completed) workout.</summary>
public sealed record ExerciseSession(Guid WorkoutId, DateTime StartedAt, IReadOnlyList<SetEntry> Sets)
{
    public DateOnly Date => DateOnly.FromDateTime(StartedAt);

    public decimal BestEstimatedOneRepMax => Sets.Count == 0 ? 0 : Sets.Max(s => OneRepMax.Epley(s.WeightKg, s.Reps));

    public decimal Volume => Sets.Sum(s => s.Volume);
}

public static class Sessions
{
    /// <summary>
    /// Chronological sessions of an exercise across completed workouts. If the exercise
    /// appears more than once in a workout, its sets are merged into one session.
    /// With <paramref name="statsOnly"/> (default) only sets that count for stats are kept
    /// (completed, not warm-up); otherwise every set is kept, e.g. to repeat set positions.
    /// </summary>
    public static IReadOnlyList<ExerciseSession> ForExercise(IEnumerable<Workout> workouts, Guid exerciseId, bool statsOnly = true) =>
        workouts
            .Where(w => w.IsCompleted)
            .OrderBy(w => w.StartedAt)
            .Select(w => new ExerciseSession(
                w.Id,
                w.StartedAt,
                w.Exercises
                    .Where(e => e.ExerciseId == exerciseId)
                    .OrderBy(e => e.Order)
                    .SelectMany(e => e.OrderedSets)
                    .Where(s => !statsOnly || s.CountsForStats)
                    .ToList()))
            .Where(s => s.Sets.Count > 0)
            .ToList();

    /// <summary>
    /// Stats sessions of every exercise in one pass (same result as calling <see cref="ForExercise"/>
    /// per exercise, much cheaper when all exercises are needed).
    /// </summary>
    public static IReadOnlyDictionary<Guid, IReadOnlyList<ExerciseSession>> ByExercise(IEnumerable<Workout> workouts)
    {
        var result = new Dictionary<Guid, List<ExerciseSession>>();
        foreach (var w in workouts.Where(w => w.IsCompleted).OrderBy(w => w.StartedAt))
        {
            foreach (var group in w.Exercises.OrderBy(e => e.Order).GroupBy(e => e.ExerciseId))
            {
                var sets = group.SelectMany(e => e.OrderedSets).Where(s => s.CountsForStats).ToList();
                if (sets.Count == 0) continue;
                if (!result.TryGetValue(group.Key, out var list)) result[group.Key] = list = new List<ExerciseSession>();
                list.Add(new ExerciseSession(w.Id, w.StartedAt, sets));
            }
        }
        return result.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<ExerciseSession>)kv.Value);
    }
}
