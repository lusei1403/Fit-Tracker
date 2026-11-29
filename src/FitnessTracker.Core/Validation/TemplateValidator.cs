using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Validation;

public static class TemplateValidator
{
    public const int MaxNameLength = 60;
    public const int MaxExercises = 20;
    public const int MaxSets = 10;
    public const int MaxTargetReps = 100;
    public const int MaxRestSeconds = 900;

    public static IReadOnlyList<string> Validate(
        WorkoutTemplate template, IEnumerable<WorkoutTemplate> existing, ISet<Guid> knownExerciseIds)
    {
        var errors = new List<string>();
        var name = template.Name?.Trim() ?? string.Empty;
        if (name.Length == 0) errors.Add("Name fehlt.");
        if (name.Length > MaxNameLength) errors.Add($"Name darf höchstens {MaxNameLength} Zeichen haben.");
        if (name.Length > 0 && existing.Any(t => t.Id != template.Id
                && string.Equals(t.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)))
            errors.Add($"Es gibt schon einen Plan „{name}“.");
        if (template.Exercises.Count == 0) errors.Add("Füge mindestens eine Übung hinzu.");
        if (template.Exercises.Count > MaxExercises) errors.Add($"Höchstens {MaxExercises} Übungen pro Plan.");
        foreach (var e in template.Exercises)
        {
            if (!knownExerciseIds.Contains(e.ExerciseId)) errors.Add("Plan enthält eine unbekannte Übung.");
            if (e.Sets < 1 || e.Sets > MaxSets) errors.Add($"Sätze müssen zwischen 1 und {MaxSets} liegen.");
            if (e.TargetReps < 1 || e.TargetReps > MaxTargetReps) errors.Add($"Wiederholungen müssen zwischen 1 und {MaxTargetReps} liegen.");
            if (e.RestSeconds is < 0 or > MaxRestSeconds) errors.Add($"Pause muss zwischen 0 und {MaxRestSeconds} Sekunden liegen.");
        }
        return errors.Distinct().ToList();
    }
}
