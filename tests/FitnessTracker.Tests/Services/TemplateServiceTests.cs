using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;

namespace FitnessTracker.Tests.Services;

public class TemplateServiceTests
{
    private static readonly Guid Bench = SeedData.Exercises.Single(e => e.Name == "Bankdrücken").Id;
    private static readonly Guid Row = SeedData.Exercises.Single(e => e.Name == "Langhantelrudern").Id;

    private static WorkoutTemplate Plan(string name, params (Guid ex, int sets, int reps)[] items) => new()
    {
        Name = name,
        Exercises = items.Select((x, i) => new TemplateExercise { ExerciseId = x.ex, Order = i, Sets = x.sets, TargetReps = x.reps }).ToList(),
    };

    [Theory]
    [InlineData("", 3, 5)]
    [InlineData("Push", 0, 5)]
    [InlineData("Push", 11, 5)]
    [InlineData("Push", 3, 0)]
    public async Task Validation_rejects_bad_templates(string name, int sets, int reps)
    {
        var app = await new TestApp().SeededAsync();
        await Assert.ThrowsAsync<ValidationException>(() => app.TemplateService.SaveAsync(Plan(name, (Bench, sets, reps))));
    }

    [Fact]
    public async Task Validation_rejects_empty_duplicate_and_unknown_exercise()
    {
        var app = await new TestApp().SeededAsync();
        await app.TemplateService.SaveAsync(Plan("Push", (Bench, 3, 5)));
        await Assert.ThrowsAsync<ValidationException>(() => app.TemplateService.SaveAsync(Plan(" push ", (Bench, 3, 5))));
        await Assert.ThrowsAsync<ValidationException>(() => app.TemplateService.SaveAsync(Plan("Leer")));
        await Assert.ThrowsAsync<ValidationException>(() => app.TemplateService.SaveAsync(Plan("X", (Guid.NewGuid(), 3, 5))));
    }

    [Fact]
    public async Task Start_creates_workout_with_target_sets_prefilled()
    {
        var app = await new TestApp().SeededAsync();
        var w0 = await app.WorkoutService.StartAsync();
        var we0 = await app.WorkoutService.AddExerciseAsync(w0, Bench);
        await app.WorkoutService.UpdateSetAsync(w0, we0.Sets[0], 80, 5, null);
        await app.WorkoutService.FinishAsync(w0, keepUncompleted: true);

        var plan = Plan("Push", (Row, 2, 8), (Bench, 3, 5));
        await app.TemplateService.SaveAsync(plan);
        var w = await app.TemplateService.StartAsync(plan.Id);

        Assert.Equal(plan.Id, w.TemplateId);
        Assert.Equal([Row, Bench], w.Exercises.OrderBy(e => e.Order).Select(e => e.ExerciseId));
        var bench = w.Exercises.Single(e => e.ExerciseId == Bench);
        Assert.Equal(3, bench.Sets.Count);
        Assert.All(bench.Sets, s => { Assert.Equal(80m, s.WeightKg); Assert.Equal(5, s.Reps); Assert.False(s.IsCompleted); });
        Assert.Equal(2, w.Exercises.Single(e => e.ExerciseId == Row).Sets.Count);
        Assert.Equal(w.Id, (await app.WorkoutService.GetActiveAsync())!.Id);
    }

    [Fact]
    public async Task Start_returns_active_workout_if_one_exists()
    {
        var app = await new TestApp().SeededAsync();
        var active = await app.WorkoutService.StartAsync();
        var plan = Plan("Push", (Bench, 3, 5));
        await app.TemplateService.SaveAsync(plan);
        var w = await app.TemplateService.StartAsync(plan.Id);
        Assert.Equal(active.Id, w.Id);
        Assert.Empty(w.Exercises);
    }

    [Fact]
    public async Task Start_skips_exercises_that_no_longer_exist()
    {
        var app = await new TestApp().SeededAsync();
        var plan = Plan("Push", (Bench, 1, 5), (Row, 1, 5));
        await app.TemplateService.SaveAsync(plan);
        await app.Exercises.DeleteAsync(Row);
        var w = await app.TemplateService.StartAsync(plan.Id);
        Assert.Equal([Bench], w.Exercises.Select(e => e.ExerciseId));
    }

    private static async Task<(TestApp app, WorkoutTemplate a, WorkoutTemplate b, WorkoutTemplate c)> RotationAsync()
    {
        var app = await new TestApp().SeededAsync();
        var a = Plan("A", (Bench, 1, 5)); var b = Plan("B", (Row, 1, 5)); var c = Plan("C", (Bench, 1, 8));
        foreach (var p in new[] { a, b, c }) await app.TemplateService.SaveAsync(p);
        var s = await app.Settings.GetAsync();
        s.PlanMode = PlanMode.Rotation;
        s.RotationOrder = [a.Id, b.Id, c.Id];
        await app.Settings.SaveAsync(s);
        return (app, a, b, c);
    }

    private static async Task CompleteAsync(TestApp app, WorkoutTemplate plan)
    {
        var w = await app.TemplateService.StartAsync(plan.Id);
        await app.WorkoutService.FinishAsync(w, keepUncompleted: true);
        app.Time.Now = app.Time.Now.AddDays(1);
    }

    [Fact]
    public async Task Rotation_starts_with_first_and_follows_last_used()
    {
        var (app, a, b, c) = await RotationAsync();
        Assert.Equal(a.Id, (await app.TemplateService.GetNextInRotationAsync())!.Id);
        await CompleteAsync(app, b);
        Assert.Equal(c.Id, (await app.TemplateService.GetNextInRotationAsync())!.Id);
        await CompleteAsync(app, c);
        Assert.Equal(a.Id, (await app.TemplateService.GetNextInRotationAsync())!.Id);
    }

    [Fact]
    public async Task Rotation_ignores_workouts_without_plan()
    {
        var (app, a, b, _) = await RotationAsync();
        await CompleteAsync(app, a);
        var free = await app.WorkoutService.StartAsync();
        await app.WorkoutService.AddExerciseAsync(free, Bench);
        await app.WorkoutService.FinishAsync(free, keepUncompleted: true);
        Assert.Equal(b.Id, (await app.TemplateService.GetNextInRotationAsync())!.Id);
    }

    [Fact]
    public async Task Rotation_skips_deleted_and_unknown_ids()
    {
        var (app, a, b, c) = await RotationAsync();
        var s = await app.Settings.GetAsync();
        s.RotationOrder = [a.Id, Guid.NewGuid(), b.Id, c.Id];
        await app.Settings.SaveAsync(s);
        await app.Templates.DeleteAsync(b.Id);
        await CompleteAsync(app, a);
        Assert.Equal(c.Id, (await app.TemplateService.GetNextInRotationAsync())!.Id);
    }

    [Fact]
    public async Task Rotation_when_last_used_plan_left_rotation_starts_over()
    {
        var (app, a, b, _) = await RotationAsync();
        await CompleteAsync(app, b);
        var s = await app.Settings.GetAsync();
        s.RotationOrder = [a.Id];
        await app.Settings.SaveAsync(s);
        Assert.Equal(a.Id, (await app.TemplateService.GetNextInRotationAsync())!.Id);
    }

    [Fact]
    public async Task Rotation_empty_returns_null()
    {
        var app = await new TestApp().SeededAsync();
        Assert.Null(await app.TemplateService.GetNextInRotationAsync());
    }

    [Fact]
    public async Task Delete_removes_from_rotation_and_keeps_workouts()
    {
        var (app, a, b, c) = await RotationAsync();
        await CompleteAsync(app, a);
        await app.TemplateService.DeleteAsync(a.Id);
        Assert.Equal([b.Id, c.Id], (await app.Settings.GetAsync()).RotationOrder);
        Assert.Single(await app.WorkoutService.GetHistoryAsync());
        Assert.DoesNotContain(await app.TemplateService.GetAllAsync(), t => t.Id == a.Id);
    }

    [Fact]
    public async Task GetAll_sorted_by_order_then_name()
    {
        var app = await new TestApp().SeededAsync();
        var p1 = Plan("Zug", (Row, 1, 5)); p1.Order = 0;
        var p2 = Plan("Drück", (Bench, 1, 5)); p2.Order = 0;
        var p3 = Plan("Beine", (Bench, 1, 5)); p3.Order = -1;
        foreach (var p in new[] { p1, p2, p3 }) await app.TemplateService.SaveAsync(p);
        Assert.Equal(["Beine", "Drück", "Zug"], (await app.TemplateService.GetAllAsync()).Select(t => t.Name));
    }
}
