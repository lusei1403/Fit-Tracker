using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class GoalProgressTests
{
    private static readonly DateOnly Today = new(2026, 11, 26);

    private static Goal G(GoalType type, decimal start, decimal target, Guid? ex = null) =>
        new() { Type = type, StartValue = start, TargetValue = target, ExerciseId = ex };

    private static BodyMeasurement Weight(int day, decimal kg) => new() { Date = new DateOnly(2026, 11, day), WeightKg = kg };

    [Fact]
    public void One_rep_max_goal_halfway()
    {
        // 95 kg × 1 → e1RM 95
        var w = Workout(Day(2026, 11, 20), Bench, (95, 1));
        var s = GoalProgress.Evaluate(G(GoalType.ExerciseOneRepMax, 90, 100, Bench.Id), [w], [], Today);
        Assert.Equal(95m, s.Current);
        Assert.Equal(50m, s.Percent);
        Assert.False(s.Reached);
    }

    [Fact]
    public void Heaviest_weight_goal_uses_heaviest_set()
    {
        var w = Workout(Day(2026, 11, 20), Bench, (100, 1), (90, 8));
        var s = GoalProgress.Evaluate(G(GoalType.ExerciseHeaviest, 80, 100, Bench.Id), [w], [], Today);
        Assert.Equal(100m, s.Current);
        Assert.True(s.Reached);
        Assert.Equal(100m, s.Percent);
    }

    [Fact]
    public void Decreasing_body_weight_goal()
    {
        var s = GoalProgress.Evaluate(G(GoalType.BodyWeight, 90, 80), [], [Weight(1, 88), Weight(20, 85)], Today);
        Assert.Equal(85m, s.Current);
        Assert.Equal(50m, s.Percent);
        Assert.False(s.Reached);
    }

    [Fact]
    public void Past_target_is_clamped_and_reached()
    {
        var s = GoalProgress.Evaluate(G(GoalType.BodyWeight, 90, 80), [], [Weight(20, 78)], Today);
        Assert.Equal(100m, s.Percent);
        Assert.True(s.Reached);
    }

    [Fact]
    public void Wrong_direction_is_clamped_to_zero()
    {
        var s = GoalProgress.Evaluate(G(GoalType.BodyWeight, 90, 80), [], [Weight(20, 93)], Today);
        Assert.Equal(0m, s.Percent);
    }

    [Fact]
    public void Start_equal_to_target_does_not_divide_by_zero()
    {
        var reached = GoalProgress.Evaluate(G(GoalType.ExerciseHeaviest, 100, 100, Bench.Id), [Workout(Day(2026, 11, 20), Bench, (100, 1))], [], Today);
        Assert.Equal(100m, reached.Percent);
        var notYet = GoalProgress.Evaluate(G(GoalType.ExerciseHeaviest, 100, 100, Bench.Id), [], [], Today);
        Assert.Equal(0m, notYet.Percent);
    }

    [Fact]
    public void No_body_weight_data_counts_as_start()
    {
        var s = GoalProgress.Evaluate(G(GoalType.BodyWeight, 90, 80), [], [], Today);
        Assert.Equal(90m, s.Current);
        Assert.Equal(0m, s.Percent);
    }

    [Fact]
    public void Workouts_per_week_counts_this_week()
    {
        var ws = new[] { Workout(Day(2026, 11, 23), Bench, (50, 5)), Workout(Day(2026, 11, 25), Bench, (50, 5)), Workout(Day(2026, 11, 20), Bench, (50, 5)) };
        var s = GoalProgress.Evaluate(G(GoalType.WorkoutsPerWeek, 0, 4), ws, [], Today);
        Assert.Equal(2m, s.Current);
        Assert.Equal(50m, s.Percent);
    }

    [Fact]
    public async Task Create_sets_start_value_from_current_state()
    {
        var app = await new TestApp().SeededAsync();
        await app.MeasurementService.SaveAsync(Weight(20, 88));
        var g = await app.GoalService.CreateAsync(GoalType.BodyWeight, null, 80, null);
        Assert.Equal(88m, g.StartValue);
        Assert.Single(await app.GoalService.GetAllAsync());
    }

    [Theory]
    [InlineData(GoalType.ExerciseOneRepMax, false, 100)]
    [InlineData(GoalType.WorkoutsPerWeek, false, 15)]
    [InlineData(GoalType.WorkoutsPerWeek, false, 2.5)]
    [InlineData(GoalType.BodyWeight, false, 0)]
    [InlineData(GoalType.BodyWeight, false, 500)]
    public async Task Create_validates(GoalType type, bool withExercise, double target)
    {
        var app = await new TestApp().SeededAsync();
        Guid? ex = withExercise ? Core.Services.SeedData.Exercises[0].Id : null;
        await Assert.ThrowsAsync<ValidationException>(() => app.GoalService.CreateAsync(type, ex, (decimal)target, null));
    }

    [Fact]
    public async Task Create_exercise_goal_requires_known_exercise()
    {
        var app = await new TestApp().SeededAsync();
        await Assert.ThrowsAsync<ValidationException>(() => app.GoalService.CreateAsync(GoalType.ExerciseHeaviest, Guid.NewGuid(), 100, null));
        var ok = await app.GoalService.CreateAsync(GoalType.ExerciseHeaviest, Core.Services.SeedData.Exercises[0].Id, 100, new DateOnly(2027, 3, 1));
        Assert.Equal(0m, ok.StartValue);
    }

    [Fact]
    public async Task GetWithStatus_includes_forecast()
    {
        var app = await new TestApp().SeededAsync();
        var bench = Core.Services.SeedData.Exercises[0].Id;
        for (var i = 0; i < 5; i++)
        {
            var w = await app.WorkoutService.StartAsync();
            var we = await app.WorkoutService.AddExerciseAsync(w, bench);
            await app.WorkoutService.UpdateSetAsync(w, we.Sets[0], 90 + i * 2.5m, 1, null);
            await app.WorkoutService.FinishAsync(w, keepUncompleted: true);
            app.Time.Now = app.Time.Now.AddDays(7);
        }
        await app.GoalService.CreateAsync(GoalType.ExerciseOneRepMax, bench, 120, null);
        var g = Assert.Single(await app.GoalService.GetWithStatusAsync());
        Assert.NotNull(g.Forecast);
        Assert.True(g.Forecast > DateOnly.FromDateTime(app.Time.Now));
    }
}
