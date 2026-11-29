using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;

namespace FitnessTracker.Tests.Services;

public class ExerciseServiceTests
{
    [Fact]
    public void Seed_has_about_twenty_unique_valid_exercises()
    {
        Assert.InRange(SeedData.Exercises.Count, 18, 25);
        Assert.Equal(SeedData.Exercises.Count, SeedData.Exercises.Select(e => e.Id).Distinct().Count());
        Assert.All(SeedData.Exercises, e => Assert.Empty(ExerciseValidator.Validate(e, SeedData.Exercises)));
        Assert.Contains(SeedData.Exercises, e => e.Name == "Bench Press");
        Assert.Contains(SeedData.Exercises, e => e.Name == "Deadlift");
    }

    [Fact]
    public async Task Seeds_once_and_not_again_after_deleting_everything()
    {
        var app = await new TestApp().SeededAsync();
        Assert.Equal(SeedData.Exercises.Count, app.Exercises.Count);

        await app.Exercises.ReplaceAllAsync([]);
        await app.ExerciseService.EnsureSeededAsync();

        Assert.Equal(0, app.Exercises.Count);
    }

    [Fact]
    public async Task Save_trims_and_validates()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.ExerciseService;

        var e = new Exercise { Name = "  Face Pull ", MuscleGroup = MuscleGroup.Shoulders, Equipment = Equipment.Cable };
        await svc.SaveAsync(e);
        Assert.Equal("Face Pull", (await svc.GetAsync(e.Id))!.Name);

        await Assert.ThrowsAsync<ValidationException>(() => svc.SaveAsync(new Exercise { Name = "bench press" }));
    }

    [Fact]
    public async Task Archived_exercises_are_hidden_by_default()
    {
        var app = await new TestApp().SeededAsync();
        var bench = SeedData.Exercises[0].Id;

        await app.ExerciseService.SetArchivedAsync(bench, true);

        Assert.DoesNotContain(await app.ExerciseService.GetAllAsync(), e => e.Id == bench);
        Assert.Contains(await app.ExerciseService.GetAllAsync(includeArchived: true), e => e.Id == bench);
    }

    [Fact]
    public async Task Cannot_delete_used_exercise()
    {
        var app = await new TestApp().SeededAsync();
        var bench = SeedData.Exercises[0].Id;
        var w = await app.WorkoutService.StartAsync();
        await app.WorkoutService.AddExerciseAsync(w, bench);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => app.ExerciseService.DeleteAsync(bench));
        Assert.Contains("Archive", ex.Message);

        var unused = SeedData.Exercises[1].Id;
        await app.ExerciseService.DeleteAsync(unused);
        Assert.Null(await app.ExerciseService.GetAsync(unused));
    }
}
