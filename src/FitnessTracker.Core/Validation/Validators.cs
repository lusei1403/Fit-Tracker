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
        if (weightKg < 0) errors.Add("Gewicht darf nicht negativ sein.");
        if (weightKg > Limits.MaxWeightKg) errors.Add($"Gewicht darf höchstens {Limits.MaxWeightKg:0} kg sein.");
        if (reps < 1) errors.Add("Mindestens 1 Wiederholung.");
        if (reps > Limits.MaxReps) errors.Add($"Wiederholungen dürfen höchstens {Limits.MaxReps} sein.");
        if (rpe is { } r)
        {
            if (r < Limits.MinRpe || r > Limits.MaxRpe) errors.Add("RPE muss zwischen 1 und 10 liegen.");
            else if (r * 2 != decimal.Truncate(r * 2)) errors.Add("RPE nur in 0,5er-Schritten.");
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
    public const int MaxExerciseNotesLength = 500;

    public static IReadOnlyList<string> Validate(Exercise exercise, IEnumerable<Exercise> existing)
    {
        var errors = new List<string>();
        var name = exercise.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) errors.Add("Name fehlt.");
        if (name.Length > Limits.MaxExerciseNameLength)
            errors.Add($"Name darf höchstens {Limits.MaxExerciseNameLength} Zeichen haben.");
        if ((exercise.Notes?.Length ?? 0) > MaxExerciseNotesLength) errors.Add($"Notiz darf höchstens {MaxExerciseNotesLength} Zeichen haben.");
        if (!Enum.IsDefined(exercise.MuscleGroup)) errors.Add("Unbekannte Muskelgruppe.");
        if (!Enum.IsDefined(exercise.Equipment)) errors.Add("Unbekannte Ausrüstung.");
        if (name.Length > 0 && existing.Any(e => e.Id != exercise.Id
                && string.Equals(e.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)))
            errors.Add($"Es gibt schon eine Übung „{name}“.");
        return errors;
    }
}

public static class WorkoutValidator
{
    public static IReadOnlyList<string> Validate(Workout workout)
    {
        var errors = new List<string>();
        if (workout.CompletedAt is { } end && end < workout.StartedAt)
            errors.Add("Das Training kann nicht vor seinem Start enden.");
        if (workout.PausedSeconds < 0 || workout.PausedAt is { } p && p < workout.StartedAt
            || workout.CompletedAt is { } e && e >= workout.StartedAt && workout.PausedSeconds > (e - workout.StartedAt).TotalSeconds + 1)
            errors.Add("Ungültige Pausenzeit.");
        if ((workout.Notes?.Length ?? 0) > Limits.MaxNotesLength)
            errors.Add($"Notizen dürfen höchstens {Limits.MaxNotesLength} Zeichen haben.");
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
