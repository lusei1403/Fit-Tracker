using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Validation;

public static class Limits
{
    public const decimal MaxWeightKg = 1000m;
    public const int MaxReps = 1000;
    public const decimal MinRpe = 1m;
    public const decimal MaxRpe = 10m;
    public const int MaxExerciseNameLength = 80;
    public const int MaxNotesLength = 2000;
}

public static class SetValidator
{
    public static IReadOnlyList<string> Validate(SetEntry set) => Validate(set.WeightKg, set.Reps, set.Rpe);

    public static IReadOnlyList<string> Validate(decimal weightKg, int reps, decimal? rpe)
    {
        var errors = new List<string>();
        if (weightKg < 0) errors.Add("Weight cannot be negative.");
        if (weightKg > Limits.MaxWeightKg) errors.Add($"Weight cannot exceed {Limits.MaxWeightKg} kg.");
        if (reps < 1) errors.Add("Reps must be at least 1.");
        if (reps > Limits.MaxReps) errors.Add($"Reps cannot exceed {Limits.MaxReps}.");
        if (rpe is { } r)
        {
            if (r < Limits.MinRpe || r > Limits.MaxRpe) errors.Add("RPE must be between 1 and 10.");
            else if (r * 2 != decimal.Truncate(r * 2)) errors.Add("RPE must be in steps of 0.5.");
        }
        return errors;
    }

    public static void EnsureValid(SetEntry set)
    {
        var errors = Validate(set);
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}

public static class ExerciseValidator
{
    public static IReadOnlyList<string> Validate(Exercise exercise, IEnumerable<Exercise> existing)
    {
        var errors = new List<string>();
        var name = exercise.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) errors.Add("Name is required.");
        if (name.Length > Limits.MaxExerciseNameLength)
            errors.Add($"Name cannot exceed {Limits.MaxExerciseNameLength} characters.");
        if (!Enum.IsDefined(exercise.MuscleGroup)) errors.Add("Unknown muscle group.");
        if (!Enum.IsDefined(exercise.Equipment)) errors.Add("Unknown equipment.");
        if (name.Length > 0 && existing.Any(e => e.Id != exercise.Id
                && string.Equals(e.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)))
            errors.Add($"An exercise named \"{name}\" already exists.");
        return errors;
    }
}

public static class WorkoutValidator
{
    public static IReadOnlyList<string> Validate(Workout workout)
    {
        var errors = new List<string>();
        if (workout.CompletedAt is { } end && end < workout.StartedAt)
            errors.Add("Workout cannot end before it starts.");
        if ((workout.Notes?.Length ?? 0) > Limits.MaxNotesLength)
            errors.Add($"Notes cannot exceed {Limits.MaxNotesLength} characters.");
        foreach (var set in workout.AllSets)
            errors.AddRange(SetValidator.Validate(set));
        return errors.Distinct().ToList();
    }

    public static void EnsureValid(Workout workout)
    {
        var errors = Validate(workout);
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}
