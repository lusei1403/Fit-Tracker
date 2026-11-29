using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;

namespace FitnessTracker.Tests.Services;

public class BackupServiceTests
{
    private static readonly Guid Bench = SeedData.Exercises.Single(e => e.Name == "Bench Press").Id;

    private static async Task<TestApp> AppWithWorkoutAsync()
    {
        var app = await new TestApp().SeededAsync();
        var w = await app.WorkoutService.StartAsync();
        var we = await app.WorkoutService.AddExerciseAsync(w, Bench);
        await app.WorkoutService.UpdateSetAsync(w, we.Sets[0], 82.5m, 5, 8.5m);
        await app.WorkoutService.FinishAsync(w, keepUncompleted: true);
        var s = await app.Settings.GetAsync();
        s.Unit = WeightUnit.Lb;
        await app.Settings.SaveAsync(s);
        return app;
    }

    [Fact]
    public async Task Export_then_replace_import_round_trips_everything()
    {
        var source = await AppWithWorkoutAsync();
        var json = await source.BackupService.ExportAsync();

        var target = new TestApp();
        var result = await target.BackupService.ImportAsync(json, ImportMode.Replace);

        Assert.Equal(new ImportResult(SeedData.Exercises.Count, 1), result);
        var w = Assert.Single(await target.WorkoutService.GetHistoryAsync());
        var set = w.Exercises[0].Sets[0];
        Assert.Equal((82.5m, 5, 8.5m), (set.WeightKg, set.Reps, set.Rpe));
        Assert.Equal(Bench, w.Exercises[0].ExerciseId);
        var settings = await target.Settings.GetAsync();
        Assert.Equal(WeightUnit.Lb, settings.Unit);
        Assert.True(settings.ExercisesSeeded);
    }

    [Fact]
    public async Task Export_is_readable_json_with_enum_names_and_no_computed_fields()
    {
        var json = await (await AppWithWorkoutAsync()).BackupService.ExportAsync();
        Assert.Contains("\"formatVersion\": 2", json);
        Assert.DoesNotContain("countsForStats", json);
        Assert.Contains("\"muscleGroup\": \"Chest\"", json);
        Assert.DoesNotContain("allSets", json);
        Assert.DoesNotContain("\"volume\"", json);
    }

    [Fact]
    public async Task Replace_removes_local_data_not_in_backup()
    {
        var json = await new TestApp().BackupService.ExportAsync(); // empty backup
        var app = await AppWithWorkoutAsync();

        await app.BackupService.ImportAsync(json, ImportMode.Replace);

        Assert.Empty(await app.WorkoutService.GetAllAsync());
        Assert.Equal(0, app.Exercises.Count);
    }

    [Fact]
    public async Task Merge_keeps_local_data_and_maps_same_named_exercises()
    {
        var app = await AppWithWorkoutAsync();
        var foreignBench = new Exercise { Name = "bench press", MuscleGroup = MuscleGroup.Chest };
        var newEx = new Exercise { Name = "Face Pull", MuscleGroup = MuscleGroup.Shoulders, Equipment = Equipment.Cable };
        var foreignWorkout = TestData.Workout(TestData.Day(2026, 11, 1), foreignBench, (100, 3));
        var doc = new BackupDocument { App = BackupDocument.AppId, Exercises = [foreignBench, newEx], Workouts = [foreignWorkout] };
        var json = System.Text.Json.JsonSerializer.Serialize(doc, JsonDefaults.Options);

        await app.BackupService.ImportAsync(json, ImportMode.Merge);

        var all = await app.WorkoutService.GetHistoryAsync();
        Assert.Equal(2, all.Count);
        Assert.All(all, w => Assert.Equal(Bench, w.Exercises[0].ExerciseId));
        Assert.Equal(SeedData.Exercises.Count + 1, app.Exercises.Count);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"app\":\"Other\"}")]
    [InlineData("{\"app\":\"FitnessTracker\",\"formatVersion\":99}")]
    public void Parse_rejects_bad_files(string json)
    {
        Assert.Throws<ValidationException>(() => BackupService.Parse(json));
    }

    [Fact]
    public void Parse_rejects_invalid_sets_and_dangling_references()
    {
        var ex = new Exercise { Name = "X" };
        var bad = TestData.Workout(TestData.Day(2026, 1, 1), ex, (-5, 5));
        var dangling = TestData.Workout(TestData.Day(2026, 1, 2), new Exercise(), (5, 5));
        var json = System.Text.Json.JsonSerializer.Serialize(
            new BackupDocument { App = BackupDocument.AppId, Exercises = [ex], Workouts = [bad, dangling] }, JsonDefaults.Options);

        var err = Assert.Throws<ValidationException>(() => BackupService.Parse(json));
        Assert.Contains(err.Errors, e => e.Contains("negative"));
        Assert.Contains(err.Errors, e => e.Contains("not in the backup"));
    }

    [Fact]
    public async Task Failed_import_changes_nothing()
    {
        var app = await AppWithWorkoutAsync();
        await Assert.ThrowsAsync<ValidationException>(() => app.BackupService.ImportAsync("{}", ImportMode.Replace));
        Assert.Single(await app.WorkoutService.GetAllAsync());
    }

    [Fact]
    public void File_name_contains_date()
    {
        var app = new TestApp();
        Assert.Equal("fitness-backup-2026-11-26.json", app.BackupService.SuggestedFileName());
    }

    private static async Task<TestApp> FullAppAsync()
    {
        var app = await AppWithWorkoutAsync();
        var plan = new WorkoutTemplate { Name = "Push", Exercises = [new TemplateExercise { ExerciseId = Bench, Sets = 3, TargetReps = 5 }] };
        await app.TemplateService.SaveAsync(plan);
        await app.MeasurementService.SaveAsync(new BodyMeasurement { Date = new DateOnly(2026, 11, 1), WeightKg = 84 });
        await app.GoalService.CreateAsync(GoalType.ExerciseHeaviest, Bench, 100, null);
        var s = await app.Settings.GetAsync();
        s.PlanMode = PlanMode.Rotation; s.RotationOrder = [plan.Id]; s.DefaultRestSeconds = 90; s.BarWeightKg = 15;
        await app.Settings.SaveAsync(s);
        return app;
    }

    [Fact]
    public async Task V2_round_trip_includes_plans_goals_measurements_and_settings()
    {
        var json = await (await FullAppAsync()).BackupService.ExportAsync();
        Assert.Contains("\"formatVersion\": 2", json);

        var target = new TestApp();
        await target.BackupService.ImportAsync(json, ImportMode.Replace);

        Assert.Single(await target.TemplateService.GetAllAsync());
        Assert.Single(await target.MeasurementService.GetAllAsync());
        Assert.Single(await target.GoalService.GetAllAsync());
        var s = await target.Settings.GetAsync();
        Assert.Equal((PlanMode.Rotation, 90, 15m), (s.PlanMode, s.DefaultRestSeconds, s.BarWeightKg));
        Assert.Single(s.RotationOrder);
    }

    [Fact]
    public async Task V1_backup_still_imports_with_sets_completed()
    {
        var v1 = """
        {"app":"FitnessTracker","formatVersion":1,"exportedAt":"2026-01-01T10:00:00",
         "exercises":[{"id":"0b6f6a4e-0001-4000-8000-000000000001","name":"Bench Press","muscleGroup":"Chest","equipment":"Barbell","isArchived":false}],
         "workouts":[{"id":"11111111-1111-4111-8111-111111111111","startedAt":"2026-01-01T09:00:00","completedAt":"2026-01-01T10:00:00",
           "exercises":[{"id":"22222222-2222-4222-8222-222222222222","exerciseId":"0b6f6a4e-0001-4000-8000-000000000001","order":0,
             "sets":[{"id":"33333333-3333-4333-8333-333333333333","order":0,"weightKg":100,"reps":5}]}]}]}
        """;
        var app = new TestApp();
        var result = await app.BackupService.ImportAsync(v1, ImportMode.Replace);
        Assert.Equal(new ImportResult(1, 1), result);
        var set = (await app.WorkoutService.GetHistoryAsync())[0].Exercises[0].Sets[0];
        Assert.True(set.IsCompleted);
        Assert.Equal(SetType.Working, set.Type);
    }

    [Fact]
    public void Parse_rejects_plan_with_unknown_exercise_and_invalid_measurement()
    {
        var ex = new Exercise { Name = "X" };
        var doc = new BackupDocument
        {
            App = BackupDocument.AppId,
            Exercises = [ex],
            Templates = [new WorkoutTemplate { Name = "P", Exercises = [new TemplateExercise { ExerciseId = Guid.NewGuid(), Sets = 3, TargetReps = 5 }] }],
            Measurements = [new BodyMeasurement { Date = new DateOnly(2026, 1, 1), WeightKg = 5 }],
        };
        var err = Assert.Throws<ValidationException>(() => BackupService.Parse(System.Text.Json.JsonSerializer.Serialize(doc, JsonDefaults.Options)));
        Assert.Contains(err.Errors, e => e.Contains("unbekannte Übung"));
        Assert.Contains(err.Errors, e => e.Contains("Gewicht"));
    }

    [Fact]
    public void Parse_rejects_too_large_files()
    {
        Assert.Throws<ValidationException>(() => BackupService.Parse(new string(' ', BackupService.MaxImportBytes + 1)));
    }

    [Fact]
    public void Parse_rejects_too_many_workouts()
    {
        var doc = new BackupDocument { App = BackupDocument.AppId };
        for (var i = 0; i <= BackupService.MaxWorkouts; i++) doc.Workouts.Add(new Workout { StartedAt = new DateTime(2026, 1, 1) });
        var json = System.Text.Json.JsonSerializer.Serialize(doc, new System.Text.Json.JsonSerializerOptions(JsonDefaults.Options) { WriteIndented = false });
        var err = Assert.Throws<ValidationException>(() => BackupService.Parse(json));
        Assert.Contains(err.Errors, e => e.Contains("Trainings"));
    }

    [Fact]
    public async Task Replace_clears_plans_goals_and_measurements()
    {
        var app = await FullAppAsync();
        var empty = await new TestApp().BackupService.ExportAsync();
        await app.BackupService.ImportAsync(empty, ImportMode.Replace);
        Assert.Empty(await app.TemplateService.GetAllAsync());
        Assert.Empty(await app.GoalService.GetAllAsync());
        Assert.Empty(await app.MeasurementService.GetAllAsync());
    }
}
