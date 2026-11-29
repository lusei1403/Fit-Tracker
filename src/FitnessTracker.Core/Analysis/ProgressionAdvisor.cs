using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public enum AdviceKind
{
    /// <summary>All target reps reached: add weight.</summary>
    Increase,

    /// <summary>Bodyweight exercise, all target reps reached: add a rep.</summary>
    AddRep,

    /// <summary>Plateau: lighten the load to ~90 % and build back up.</summary>
    Deload,

    /// <summary>Not all reps reached: stay at this weight.</summary>
    Repeat,
}

public sealed record ProgressionAdvice(
    AdviceKind Kind, decimal SuggestedWeightKg, int? SuggestedReps, decimal LastWeightKg, int LastReps, int LastSets);

public static class ProgressionAdvisor
{
    /// <summary>Weight step for an exercise in the user's unit.</summary>
    public static decimal Increment(Equipment equipment, WeightUnit unit) => (equipment, unit) switch
    {
        (Equipment.Barbell, WeightUnit.Kg) => 2.5m,
        (Equipment.Dumbbell, WeightUnit.Kg) => 2m,
        (_, WeightUnit.Kg) => 5m,
        (Equipment.Barbell or Equipment.Dumbbell, _) => 5m,
        _ => 10m,
    };

    /// <summary>
    /// Advice for the next session of <paramref name="exercise"/>, based on its last completed
    /// session before the current workout. Null when there is no such session.
    /// </summary>
    public static ProgressionAdvice? Advise(
        IEnumerable<Workout> history, Exercise exercise, Guid currentWorkoutId, int? targetReps, WeightUnit unit)
    {
        var previous = history.Where(w => w.Id != currentWorkoutId).ToList();
        var last = Sessions.ForExercise(previous, exercise.Id).LastOrDefault();
        if (last is null) return null;

        var working = last.Sets.Where(s => s.Type == SetType.Working).ToList();
        if (working.Count == 0) working = last.Sets.ToList();

        var top = working.Max(s => s.WeightKg);
        var target = targetReps ?? working[0].Reps;
        var topReps = working.Where(s => s.WeightKg == top).Max(s => s.Reps);
        var inc = Increment(exercise.Equipment, unit);
        var topInUnit = Math.Round(UnitConverter.FromKg(top, unit), 2);
        ProgressionAdvice Make(AdviceKind kind, decimal weightInUnit, int? reps) =>
            new(kind, UnitConverter.ToKg(weightInUnit, unit), reps, top, topReps, working.Count);

        if (top > 0 && StagnationDetector.Analyze(previous, exercise.Id).IsStagnant)
            return Make(AdviceKind.Deload, Math.Round(topInUnit * 0.9m / inc, MidpointRounding.AwayFromZero) * inc, target);

        var success = working.All(s => s.Reps >= target);
        if (!success) return Make(AdviceKind.Repeat, topInUnit, target);
        if (top == 0) return Make(AdviceKind.AddRep, 0m, target + 1);
        return Make(AdviceKind.Increase, topInUnit + inc, target);
    }
}
