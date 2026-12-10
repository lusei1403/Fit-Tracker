namespace FitnessTracker.Core.Models;

/// <summary>
/// Fast deep copies of the models. Storage caches hand out copies so callers can mutate freely,
/// which is far cheaper than re-parsing JSON on every read (matters in WebAssembly).
/// Keep in sync with the model properties (covered by CloningTests).
/// </summary>
public static class ModelCloning
{
    public static Workout Clone(Workout w) => new()
    {
        Id = w.Id,
        StartedAt = w.StartedAt,
        CompletedAt = w.CompletedAt,
        Notes = w.Notes,
        TemplateId = w.TemplateId,
        PausedAt = w.PausedAt,
        PausedSeconds = w.PausedSeconds,
        Exercises = w.Exercises.Select(e => new WorkoutExercise
        {
            Id = e.Id,
            ExerciseId = e.ExerciseId,
            Order = e.Order,
            Notes = e.Notes,
            Sets = e.Sets.Select(s => new SetEntry
            {
                Id = s.Id, Order = s.Order, WeightKg = s.WeightKg, Reps = s.Reps, Rpe = s.Rpe, Type = s.Type, IsCompleted = s.IsCompleted,
            }).ToList(),
        }).ToList(),
    };

    public static Exercise Clone(Exercise e) => new()
    {
        Id = e.Id, Name = e.Name, MuscleGroup = e.MuscleGroup, Equipment = e.Equipment, IsArchived = e.IsArchived, RestSeconds = e.RestSeconds, Notes = e.Notes,
    };

    public static WorkoutTemplate Clone(WorkoutTemplate t) => new()
    {
        Id = t.Id,
        Name = t.Name,
        Order = t.Order,
        Exercises = t.Exercises.Select(e => new TemplateExercise
        {
            ExerciseId = e.ExerciseId, Order = e.Order, Sets = e.Sets, TargetReps = e.TargetReps, RestSeconds = e.RestSeconds,
        }).ToList(),
    };

    public static Goal Clone(Goal g) => new()
    {
        Id = g.Id, Type = g.Type, ExerciseId = g.ExerciseId, TargetValue = g.TargetValue, StartValue = g.StartValue, CreatedAt = g.CreatedAt, Deadline = g.Deadline,
    };

    public static BodyMeasurement Clone(BodyMeasurement m) => new()
    {
        Id = m.Id, Date = m.Date, WeightKg = m.WeightKg, BodyFatPercent = m.BodyFatPercent,
        WaistCm = m.WaistCm, ChestCm = m.ChestCm, ArmCm = m.ArmCm, ThighCm = m.ThighCm, HipCm = m.HipCm,
    };

    public static AppSettings Clone(AppSettings s) => new()
    {
        Unit = s.Unit,
        Theme = s.Theme,
        ExercisesSeeded = s.ExercisesSeeded,
        SeedNamesLocalized = s.SeedNamesLocalized,
        LastBackupAt = s.LastBackupAt,
        PlanMode = s.PlanMode,
        DefaultRestSeconds = s.DefaultRestSeconds,
        BarWeightKg = s.BarWeightKg,
        RotationOrder = s.RotationOrder.ToList(),
        WeeklyWorkoutTarget = s.WeeklyWorkoutTarget,
        WeeklySetTarget = s.WeeklySetTarget,
        WeeklyMinuteTarget = s.WeeklyMinuteTarget,
        RankStandard = s.RankStandard,
    };
}
