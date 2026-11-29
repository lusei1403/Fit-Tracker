using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Services;

public sealed record SetSuggestion(decimal WeightKg, int Reps, decimal? Rpe, SetType Type = SetType.Working);

public static class SetSuggestions
{
    public const int DefaultReps = 8;

    /// <summary>Starting weight for an exercise that has never been logged.</summary>
    public static decimal DefaultWeightKg(Equipment equipment) => equipment switch
    {
        Equipment.Barbell => 20m,
        Equipment.Bodyweight => 0m,
        _ => 10m,
    };

    /// <summary>
    /// Suggests the next set of <paramref name="current"/>: the set at the same position in the most recent
    /// earlier session of this exercise (so warm-up ramps repeat); if that session had fewer sets,
    /// a copy of the previous set in this workout; if there is no history, a sensible default.
    /// </summary>
    public static SetSuggestion Suggest(
        IEnumerable<Workout> history, Guid currentWorkoutId, WorkoutExercise current, Equipment equipment)
    {
        var index = current.Sets.Count;
        var last = Sessions.ForExercise(history.Where(w => w.Id != currentWorkoutId), current.ExerciseId, statsOnly: false).LastOrDefault();

        if (last is not null && index < last.Sets.Count)
            return From(last.Sets[index]);

        var previous = current.OrderedSets.LastOrDefault();
        if (previous is not null) return From(previous);

        if (last is not null) return From(last.Sets[^1]);

        return new SetSuggestion(DefaultWeightKg(equipment), DefaultReps, null);
    }

    private static SetSuggestion From(SetEntry s) => new(s.WeightKg, s.Reps, s.Rpe, s.Type);
}
