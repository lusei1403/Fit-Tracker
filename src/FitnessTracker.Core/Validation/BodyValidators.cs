using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Validation;

public static class MeasurementValidator
{
    public static IReadOnlyList<string> Validate(BodyMeasurement m)
    {
        var errors = new List<string>();
        var cms = new[] { m.WaistCm, m.ChestCm, m.ArmCm, m.ThighCm, m.HipCm };
        if (m.WeightKg is null && m.BodyFatPercent is null && cms.All(c => c is null))
            errors.Add("Gib mindestens einen Wert ein.");
        if (m.WeightKg is < 20 or > 400) errors.Add("Gewicht muss zwischen 20 und 400 kg liegen.");
        if (m.BodyFatPercent is < 2 or > 70) errors.Add("Körperfett muss zwischen 2 und 70 % liegen.");
        if (cms.Any(c => c is < 10 or > 300)) errors.Add("Umfänge müssen zwischen 10 und 300 cm liegen.");
        return errors;
    }
}

public static class GoalValidator
{
    public static IReadOnlyList<string> Validate(Goal g, ISet<Guid> knownExerciseIds)
    {
        var errors = new List<string>();
        if (!Enum.IsDefined(g.Type)) errors.Add("Unbekannte Zielart.");
        var isExercise = g.Type is GoalType.ExerciseOneRepMax or GoalType.ExerciseHeaviest;
        if (isExercise && (g.ExerciseId is not { } id || !knownExerciseIds.Contains(id)))
            errors.Add("Wähle eine Übung für dieses Ziel.");
        switch (g.Type)
        {
            case GoalType.WorkoutsPerWeek when g.TargetValue < 1 || g.TargetValue > 14 || g.TargetValue != decimal.Truncate(g.TargetValue):
                errors.Add("Trainings pro Woche: 1 bis 14.");
                break;
            case GoalType.BodyWeight when g.TargetValue < 20 || g.TargetValue > 400:
                errors.Add("Zielgewicht muss zwischen 20 und 400 kg liegen.");
                break;
            case GoalType.ExerciseOneRepMax or GoalType.ExerciseHeaviest when g.TargetValue <= 0 || g.TargetValue > Limits.MaxWeightKg:
                errors.Add($"Zielgewicht muss zwischen 0 und {Limits.MaxWeightKg} kg liegen.");
                break;
        }
        return errors;
    }
}
