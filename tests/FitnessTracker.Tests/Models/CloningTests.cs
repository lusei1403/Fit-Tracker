using System.Text.Json;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Models;

public class CloningTests
{
    private static string Json<T>(T v) => JsonSerializer.Serialize(v, JsonDefaults.Options);

    [Fact]
    public void Workout_clone_is_equal_but_independent()
    {
        var w = Workout(Day(2026, 3, 1), Bench, (100, 5), (90, 8));
        w.Notes = "x"; w.TemplateId = Guid.NewGuid();
        w.Exercises[0].Sets[0].Rpe = 8.5m; w.Exercises[0].Sets[0].Type = SetType.Warmup; w.Exercises[0].Sets[1].IsCompleted = false;
        var c = ModelCloning.Clone(w);
        Assert.Equal(Json(w), Json(c));
        c.Exercises[0].Sets[0].WeightKg = 1; c.Exercises.Add(new WorkoutExercise()); c.Notes = "y";
        Assert.Equal(100m, w.Exercises[0].Sets[0].WeightKg);
        Assert.Single(w.Exercises);
        Assert.Equal("x", w.Notes);
    }

    [Fact]
    public void Other_models_clone_equal_and_independent()
    {
        var t = new WorkoutTemplate { Name = "P", Order = 2, Exercises = [new TemplateExercise { ExerciseId = Guid.NewGuid(), Sets = 3, TargetReps = 5, RestSeconds = 90 }] };
        var tc = ModelCloning.Clone(t); Assert.Equal(Json(t), Json(tc)); tc.Exercises[0].Sets = 9; Assert.Equal(3, t.Exercises[0].Sets);
        var e = new Exercise { Name = "E", RestSeconds = 60, IsArchived = true, Notes = "Sitz 4" }; Assert.Equal(Json(e), Json(ModelCloning.Clone(e)));
        var g = new Goal { Type = GoalType.BodyWeight, TargetValue = 80, StartValue = 90, Deadline = new DateOnly(2027, 1, 1) }; Assert.Equal(Json(g), Json(ModelCloning.Clone(g)));
        var m = new BodyMeasurement { Date = new DateOnly(2026, 1, 1), WeightKg = 80, HipCm = 99 }; Assert.Equal(Json(m), Json(ModelCloning.Clone(m)));
        var s = new AppSettings { RotationOrder = [Guid.NewGuid()], LastBackupAt = DateTime.Now, WeeklyWorkoutTarget = 5, WeeklySetTarget = 70, WeeklyMinuteTarget = 200 };
        var sc = ModelCloning.Clone(s); Assert.Equal(Json(s), Json(sc)); sc.RotationOrder.Clear(); Assert.Single(s.RotationOrder);
    }
}
