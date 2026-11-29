using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public sealed record WeeklyVolume(DateOnly WeekStart, IReadOnlyDictionary<MuscleGroup, decimal> VolumeByMuscleGroup)
{
    public decimal Total => VolumeByMuscleGroup.Values.Sum();
}

public static class VolumeAnalyzer
{
    /// <summary>Volume = Σ weight × reps over all sets of a workout.</summary>
    public static decimal WorkoutVolume(Workout workout) => workout.AllSets.Where(s => s.CountsForStats).Sum(s => s.Volume);

    /// <summary>
    /// Weekly volume (weight × reps) per muscle group for the <paramref name="weeks"/> weeks ending with
    /// the week containing <paramref name="today"/>. Weeks start on Monday. Every week is present (possibly empty),
    /// oldest first. Sets of unknown exercises are ignored.
    /// </summary>
    public static IReadOnlyList<WeeklyVolume> WeeklyVolumeByMuscleGroup(
        IEnumerable<Workout> workouts, IEnumerable<Exercise> exercises, DateOnly today, int weeks)
    {
        if (weeks <= 0) return [];
        var muscleOf = exercises.ToDictionary(e => e.Id, e => e.MuscleGroup);
        var lastWeek = DateHelpers.StartOfWeek(today);
        var firstWeek = lastWeek.AddDays(-7 * (weeks - 1));

        var buckets = Enumerable.Range(0, weeks)
            .ToDictionary(i => firstWeek.AddDays(7 * i), _ => new Dictionary<MuscleGroup, decimal>());

        foreach (var w in workouts.Where(w => w.IsCompleted))
        {
            var week = DateHelpers.StartOfWeek(w.Date);
            if (!buckets.TryGetValue(week, out var bucket)) continue;
            foreach (var we in w.Exercises)
            {
                if (!muscleOf.TryGetValue(we.ExerciseId, out var muscle)) continue;
                var volume = we.Sets.Where(s => s.CountsForStats).Sum(s => s.Volume);
                if (volume == 0) continue;
                bucket[muscle] = bucket.GetValueOrDefault(muscle) + volume;
            }
        }

        return buckets
            .OrderBy(kv => kv.Key)
            .Select(kv => new WeeklyVolume(kv.Key, kv.Value))
            .ToList();
    }
}
