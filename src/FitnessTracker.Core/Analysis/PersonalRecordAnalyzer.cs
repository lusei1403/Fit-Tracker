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
    public static IReadOnlyList<PersonalRecordEvent> GetRecordEvents(IEnumerable<Workout> workouts) =>
        GetRecordEvents(Sessions.ByExercise(workouts));

    /// <inheritdoc cref="GetRecordEvents(IEnumerable{Workout})"/>
    /// <param name="sessions">A prebuilt <see cref="Sessions.ByExercise"/> index, to share it between analyses.</param>
    public static IReadOnlyList<PersonalRecordEvent> GetRecordEvents(IReadOnlyDictionary<Guid, IReadOnlyList<ExerciseSession>> sessions)
    {
        var events = new List<PersonalRecordEvent>();

        foreach (var (exerciseId, list) in sessions)
        {
            decimal? bestWeight = null, best1Rm = null;
            int? bestReps = null;

            foreach (var session in list)
            {
                // One pass per session; on ties the earliest set wins (same as a stable sort).
                SetEntry heaviest = session.Sets[0], top1Rm = heaviest, mostReps = heaviest;
                var top1RmValue = OneRepMax.Epley(heaviest.WeightKg, heaviest.Reps);
                for (var i = 1; i < session.Sets.Count; i++)
                {
                    var s = session.Sets[i];
                    if (s.WeightKg > heaviest.WeightKg || (s.WeightKg == heaviest.WeightKg && s.Reps > heaviest.Reps)) heaviest = s;
                    if (s.Reps > mostReps.Reps || (s.Reps == mostReps.Reps && s.WeightKg > mostReps.WeightKg)) mostReps = s;
                    var e1 = OneRepMax.Epley(s.WeightKg, s.Reps);
                    if (e1 > top1RmValue) { top1Rm = s; top1RmValue = e1; }
                }

                if (bestWeight is { } bw && heaviest.WeightKg > bw)
                    events.Add(new(exerciseId, RecordType.HeaviestWeight, heaviest.WeightKg, bw, Record(heaviest, session)));
                if (best1Rm is { } b1 && top1RmValue > b1)
                    events.Add(new(exerciseId, RecordType.BestEstimatedOneRepMax, Math.Round(top1RmValue, 2), Math.Round(b1, 2), Record(top1Rm, session)));
                if (bestReps is { } br && mostReps.Reps > br)
                    events.Add(new(exerciseId, RecordType.MostReps, mostReps.Reps, br, Record(mostReps, session)));

                bestWeight = Math.Max(bestWeight ?? 0, heaviest.WeightKg);
                best1Rm = Math.Max(best1Rm ?? 0, top1RmValue);
                bestReps = Math.Max(bestReps ?? 0, mostReps.Reps);
            }
        }

        return events
            .OrderByDescending(e => e.Set.Date)
            .ThenBy(e => e.Type)
            .ToList();
    }

    private static SetRecord Record(SetEntry set, ExerciseSession session) =>
        new(set.WeightKg, set.Reps, session.Date, session.WorkoutId);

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
