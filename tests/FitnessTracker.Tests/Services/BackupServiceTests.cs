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
        Assert.Contains("\"formatVersion\": 1", json);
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
}
