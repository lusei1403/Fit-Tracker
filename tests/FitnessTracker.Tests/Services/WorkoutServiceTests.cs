using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;

namespace FitnessTracker.Tests.Services;

public class WorkoutServiceTests
{
    private static readonly Guid Bench = SeedData.Exercises.Single(e => e.Name == "Bench Press").Id;
    private static readonly Guid PullUp = SeedData.Exercises.Single(e => e.Name == "Pull-Up").Id;

    [Fact]
    public async Task Start_returns_existing_active_workout()
    {
        var app = await new TestApp().SeededAsync();
        var a = await app.WorkoutService.StartAsync();
        var b = await app.WorkoutService.StartAsync();

        Assert.Equal(a.Id, b.Id);
        Assert.Equal(app.Time.Now, a.StartedAt);
        Assert.Equal(a.Id, (await app.WorkoutService.GetActiveAsync())!.Id);
    }

    [Fact]
    public async Task New_exercise_without_history_gets_default_set()
    {
        var app = await new TestApp().SeededAsync();
        var w = await app.WorkoutService.StartAsync();

        var bench = await app.WorkoutService.AddExerciseAsync(w, Bench);
        var pullUp = await app.WorkoutService.AddExerciseAsync(w, PullUp);

        Assert.Equal((20m, 8), (bench.Sets[0].WeightKg, bench.Sets[0].Reps));
        Assert.Equal(0m, pullUp.Sets[0].WeightKg);
        Assert.Equal(1, pullUp.Order);
    }

    [Fact]
    public async Task Sets_are_prefilled_from_last_session_by_position()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;

        var w1 = await svc.StartAsync();
        var we1 = await svc.AddExerciseAsync(w1, Bench);
        await svc.UpdateSetAsync(w1, we1.Sets[0], 60, 8, null);
        var s2 = await svc.AddSetAsync(w1, we1);
        await svc.UpdateSetAsync(w1, s2, 80, 5, 8);
        await svc.FinishAsync(w1);

        app.Time.Now = app.Time.Now.AddDays(2);
        var w2 = await svc.StartAsync();
        Assert.NotEqual(w1.Id, w2.Id);
        var we2 = await svc.AddExerciseAsync(w2, Bench);
        var second = await svc.AddSetAsync(w2, we2);
        var third = await svc.AddSetAsync(w2, we2); // beyond last session → copy previous

        Assert.Equal((60m, 8), (we2.Sets[0].WeightKg, we2.Sets[0].Reps));
        Assert.Equal((80m, 5, 8m), (second.WeightKg, second.Reps, second.Rpe));
        Assert.Equal((80m, 5), (third.WeightKg, third.Reps));
        Assert.Equal([0, 1, 2], we2.Sets.Select(s => s.Order));
    }

    [Fact]
    public async Task Copy_last_set_duplicates_current_values()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        var we = await svc.AddExerciseAsync(w, Bench);
        await svc.UpdateSetAsync(w, we.Sets[0], 102.5m, 3, 9.5m);

        var copy = await svc.CopyLastSetAsync(w, we);

        Assert.Equal((102.5m, 3, 9.5m), (copy.WeightKg, copy.Reps, copy.Rpe));
        Assert.NotEqual(we.Sets[0].Id, copy.Id);
        var stored = (await svc.GetAsync(w.Id))!;
        Assert.Equal(2, stored.Exercises[0].Sets.Count);
    }

    [Fact]
    public async Task Update_set_rejects_invalid_values_and_keeps_old_ones()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        var we = await svc.AddExerciseAsync(w, Bench);

        await Assert.ThrowsAsync<ValidationException>(() => svc.UpdateSetAsync(w, we.Sets[0], -10, 5, null));
        await Assert.ThrowsAsync<ValidationException>(() => svc.UpdateSetAsync(w, we.Sets[0], 50, 0, null));
        Assert.Equal(20m, we.Sets[0].WeightKg);
    }

    [Fact]
    public async Task Remove_set_and_exercise_renumber_order()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        var we = await svc.AddExerciseAsync(w, Bench);
        await svc.AddSetAsync(w, we);
        await svc.AddSetAsync(w, we);
        await svc.AddExerciseAsync(w, PullUp);

        await svc.RemoveSetAsync(w, we, we.Sets[0]);
        await svc.RemoveExerciseAsync(w, we);

        var stored = (await svc.GetAsync(w.Id))!;
        Assert.Single(stored.Exercises);
        Assert.Equal(0, stored.Exercises[0].Order);
        Assert.Equal([0, 1], we.Sets.Select(s => s.Order));
    }

    [Fact]
    public async Task Move_exercise_reorders()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        var a = await svc.AddExerciseAsync(w, Bench);
        var b = await svc.AddExerciseAsync(w, PullUp);

        await svc.MoveExerciseAsync(w, b, -1);
        Assert.Equal((1, 0), (a.Order, b.Order));

        await svc.MoveExerciseAsync(w, b, -1); // already first: no-op
        Assert.Equal((1, 0), (a.Order, b.Order));
    }

    [Fact]
    public async Task Finish_drops_empty_exercises_and_completes()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        var we = await svc.AddExerciseAsync(w, Bench);
        var empty = await svc.AddExerciseAsync(w, PullUp);
        await svc.RemoveSetAsync(w, empty, empty.Sets[0]);

        app.Time.Now = app.Time.Now.AddMinutes(45);
        await svc.FinishAsync(w);

        var stored = (await svc.GetAsync(w.Id))!;
        Assert.True(stored.IsCompleted);
        Assert.Equal(app.Time.Now, stored.CompletedAt);
        Assert.Single(stored.Exercises);
        Assert.Null(await svc.GetActiveAsync());
        Assert.Single(await svc.GetHistoryAsync());
    }

    [Fact]
    public async Task Finish_without_sets_fails()
    {
        var app = await new TestApp().SeededAsync();
        var w = await app.WorkoutService.StartAsync();
        await Assert.ThrowsAsync<ValidationException>(() => app.WorkoutService.FinishAsync(w));
    }

    [Fact]
    public async Task Edit_and_delete_history()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w = await svc.StartAsync();
        await svc.AddExerciseAsync(w, Bench);
        await svc.FinishAsync(w);

        var stored = (await svc.GetAsync(w.Id))!;
        stored.Notes = "Felt strong";
        stored.Exercises[0].Sets[0].WeightKg = -1;
        await Assert.ThrowsAsync<ValidationException>(() => svc.SaveAsync(stored));

        stored.Exercises[0].Sets[0].WeightKg = 70;
        await svc.SaveAsync(stored);
        Assert.Equal("Felt strong", (await svc.GetAsync(w.Id))!.Notes);

        await svc.DeleteAsync(w.Id);
        Assert.Empty(await svc.GetHistoryAsync());
    }

    [Fact]
    public async Task Last_session_excludes_current_workout()
    {
        var app = await new TestApp().SeededAsync();
        var svc = app.WorkoutService;
        var w1 = await svc.StartAsync();
        await svc.AddExerciseAsync(w1, Bench);
        await svc.FinishAsync(w1);
        var w2 = await svc.StartAsync();
        await svc.AddExerciseAsync(w2, Bench);

        var last = await svc.GetLastSessionAsync(Bench, w2.Id);
        Assert.Equal(w1.Id, last!.WorkoutId);
        Assert.Null(await svc.GetLastSessionAsync(Bench, w1.Id));
    }

    [Fact]
    public async Task Adding_unknown_exercise_fails()
    {
        var app = await new TestApp().SeededAsync();
        var w = await app.WorkoutService.StartAsync();
        await Assert.ThrowsAsync<ValidationException>(() => app.WorkoutService.AddExerciseAsync(w, Guid.NewGuid()));
    }
}
