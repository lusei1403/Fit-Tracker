using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public enum RecordType
{
    HeaviestWeight,
    BestEstimatedOneRepMax,
    MostReps,
}

/// <summary>The set that holds a record.</summary>
public sealed record SetRecord(decimal WeightKg, int Reps, DateOnly Date, Guid WorkoutId)
{
    public decimal EstimatedOneRepMaxKg => OneRepMax.Epley(WeightKg, Reps);
}

public sealed record PersonalRecords(SetRecord HeaviestWeight, SetRecord BestEstimatedOneRepMax, SetRecord MostReps);

/// <summary>A moment a record was broken (beating the previous best, not the very first session).</summary>
public sealed record PersonalRecordEvent(
    Guid ExerciseId, RecordType Type, decimal Value, decimal? PreviousValue, SetRecord Set);

public static class PersonalRecordAnalyzer
{
    /// <summary>Current all-time records for an exercise, or null if it has never been performed.</summary>
    public static PersonalRecords? GetRecords(IEnumerable<Workout> workouts, Guid exerciseId)
    {
        var sets = Sessions.ForExercise(workouts, exerciseId)
            .SelectMany(s => s.Sets.Select(set => new SetRecord(set.WeightKg, set.Reps, s.Date, s.WorkoutId)))
            .ToList();
        if (sets.Count == 0) return null;

        // Ties: the earliest set holds the record (it was achieved first).
        var heaviest = sets.OrderByDescending(s => s.WeightKg).ThenByDescending(s => s.Reps).First();
        var best1Rm = sets.OrderByDescending(s => s.EstimatedOneRepMaxKg).First();
        var mostReps = sets.OrderByDescending(s => s.Reps).ThenByDescending(s => s.WeightKg).First();
        return new PersonalRecords(heaviest, best1Rm, mostReps);
    }

    /// <summary>
    /// All record-breaking events across all exercises, most recent first. A session counts
    /// as a PR only if it strictly beats the best of all earlier sessions, so the first
    /// session of an exercise sets a baseline rather than a PR.
    /// </summary>
    public static IReadOnlyList<PersonalRecordEvent> GetRecordEvents(IEnumerable<Workout> workouts)
    {
        var completed = workouts.Where(w => w.IsCompleted).ToList();
        var exerciseIds = completed.SelectMany(w => w.Exercises).Select(e => e.ExerciseId).Distinct();
        var events = new List<PersonalRecordEvent>();

        foreach (var exerciseId in exerciseIds)
        {
            decimal? bestWeight = null, best1Rm = null;
            int? bestReps = null;

            foreach (var session in Sessions.ForExercise(completed, exerciseId))
            {
                var records = session.Sets.Select(s => new SetRecord(s.WeightKg, s.Reps, session.Date, session.WorkoutId)).ToList();
                var heaviest = records.OrderByDescending(s => s.WeightKg).ThenByDescending(s => s.Reps).First();
                var top1Rm = records.OrderByDescending(s => s.EstimatedOneRepMaxKg).First();
                var mostReps = records.OrderByDescending(s => s.Reps).ThenByDescending(s => s.WeightKg).First();

                if (bestWeight is { } bw && heaviest.WeightKg > bw)
                    events.Add(new(exerciseId, RecordType.HeaviestWeight, heaviest.WeightKg, bw, heaviest));
                if (best1Rm is { } b1 && top1Rm.EstimatedOneRepMaxKg > b1)
                    events.Add(new(exerciseId, RecordType.BestEstimatedOneRepMax, Math.Round(top1Rm.EstimatedOneRepMaxKg, 2), Math.Round(b1, 2), top1Rm));
                if (bestReps is { } br && mostReps.Reps > br)
                    events.Add(new(exerciseId, RecordType.MostReps, mostReps.Reps, br, mostReps));

                bestWeight = Math.Max(bestWeight ?? 0, heaviest.WeightKg);
                best1Rm = Math.Max(best1Rm ?? 0, top1Rm.EstimatedOneRepMaxKg);
                bestReps = Math.Max(bestReps ?? 0, mostReps.Reps);
            }
        }

        return events
            .OrderByDescending(e => e.Set.Date)
            .ThenBy(e => e.Type)
            .ToList();
    }

    /// <summary>
    /// The heaviest set with at least r reps for each r (a 5-rep set also proves 3 reps).
    /// Ties: the earliest set. Null when no set qualifies.
    /// </summary>
    public static IReadOnlyList<RepBest> BestByReps(IEnumerable<Workout> workouts, Guid exerciseId, IEnumerable<int> repCounts)
    {
        var sets = Sessions.ForExercise(workouts, exerciseId)
            .SelectMany(s => s.Sets.Select(set => new SetRecord(set.WeightKg, set.Reps, s.Date, s.WorkoutId)))
            .ToList();
        return repCounts.Select(r => new RepBest(r,
            sets.Where(s => s.Reps >= r).OrderByDescending(s => s.WeightKg).FirstOrDefault())).ToList();
    }
}

public sealed record RepBest(int Reps, SetRecord? Set);
