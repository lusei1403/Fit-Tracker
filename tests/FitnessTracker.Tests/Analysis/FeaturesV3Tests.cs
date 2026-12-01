using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class ActivityRingsTests
{
    private static readonly DateOnly Today = new(2026, 11, 26); // Thursday

    [Fact]
    public void Weekly_rings_count_workouts_sets_and_minutes()
    {
        var w = new[]
        {
            Workout(Day(2026, 11, 23), Bench, (100, 5), (100, 5), (100, 5)),   // 60 min each (TestData)
            Workout(Day(2026, 11, 25), Squat, (100, 5), (100, 5)),
            Workout(Day(2026, 11, 20), Bench, (100, 5)),                       // last week
        };
        var r = ActivityRings.ForWeek(w, Today, new AppSettings { WeeklyWorkoutTarget = 4, WeeklySetTarget = 50, WeeklyMinuteTarget = 240 });
        Assert.Equal((2m, 4m, 0.5), (r.Workouts.Value, r.Workouts.Target, r.Workouts.Fraction));
        Assert.Equal((5m, 50m, 0.1), (r.Sets.Value, r.Sets.Target, r.Sets.Fraction));
        Assert.Equal((120m, 240m, 0.5), (r.Minutes.Value, r.Minutes.Target, r.Minutes.Fraction));
    }

    [Fact]
    public void Rings_can_overflow_and_zero_target_is_safe()
    {
        var w = Enumerable.Range(0, 3).Select(i => Workout(Day(2026, 11, 23).AddHours(i * 3), Bench, (100, 5))).ToArray();
        var r = ActivityRings.ForWeek(w, Today, new AppSettings { WeeklyWorkoutTarget = 2, WeeklySetTarget = 0, WeeklyMinuteTarget = 180 });
        Assert.Equal(1.5, r.Workouts.Fraction);
        Assert.Equal(0, r.Sets.Fraction);
        Assert.True(r.Workouts.Closed);
    }

    [Fact]
    public void Workout_goal_overrides_target()
    {
        var r = ActivityRings.ForWeek([], Today, new AppSettings { WeeklyWorkoutTarget = 3 }, workoutsPerWeekGoal: 5);
        Assert.Equal(5m, r.Workouts.Target);
    }
}

public class AchievementsTests
{
    [Fact]
    public void First_workout_and_counts()
    {
        var w = Enumerable.Range(0, 10).Select(i => Workout(Day(2026, 1, 5).AddDays(i * 7), Bench, (60, 5))).ToList();
        var a = Achievements.Evaluate(w, All).ToDictionary(x => x.Id);
        Assert.True(a["workouts-1"].Achieved);
        Assert.Equal(new DateOnly(2026, 1, 5), a["workouts-1"].AchievedOn);
        Assert.True(a["workouts-10"].Achieved);
        Assert.Equal(new DateOnly(2026, 3, 9), a["workouts-10"].AchievedOn);
        Assert.False(a["workouts-50"].Achieved);
        Assert.Equal(0.2, a["workouts-50"].Progress, 3);
    }

    [Fact]
    public void Streak_uses_best_ever_streak()
    {
        var w = Enumerable.Range(0, 5).Select(i => Workout(Day(2026, 1, 5).AddDays(i * 7), Bench, (60, 5))).ToList();
        w.Add(Workout(Day(2026, 6, 1), Bench, (60, 5)));
        var a = Achievements.Evaluate(w, All).ToDictionary(x => x.Id);
        Assert.True(a["streak-4"].Achieved);
        Assert.Equal(new DateOnly(2026, 1, 26), a["streak-4"].AchievedOn);
        Assert.False(a["streak-12"].Achieved);
    }

    [Fact]
    public void Bench_club_and_volume()
    {
        var bench = SeedData.Exercises.Single(e => e.Name == "Bankdrücken");
        var w = new List<Workout> { Workout(Day(2026, 2, 1), bench, (95, 5)), Workout(Day(2026, 3, 1), bench, (100, 1)) };
        var a = Achievements.Evaluate(w, SeedData.Exercises).ToDictionary(x => x.Id);
        Assert.True(a["club-bench-100"].Achieved);
        Assert.Equal(new DateOnly(2026, 3, 1), a["club-bench-100"].AchievedOn);
        Assert.False(a["volume-10t"].Achieved);
        Assert.Equal(0.0575, a["volume-10t"].Progress, 4); // 575 kg of 10 000
    }

    [Fact]
    public void Ids_are_unique_and_everything_has_text()
    {
        var a = Achievements.Evaluate([], All);
        Assert.Equal(a.Count, a.Select(x => x.Id).Distinct().Count());
        Assert.All(a, x => { Assert.False(string.IsNullOrWhiteSpace(x.Title)); Assert.False(string.IsNullOrWhiteSpace(x.Description)); Assert.False(x.Achieved); });
    }
}

public class PlanFromWorkoutTests
{
    [Fact]
    public async Task Creates_plan_from_finished_workout()
    {
        var app = await new TestApp().SeededAsync();
        var bench = SeedData.Exercises.Single(e => e.Name == "Bankdrücken").Id;
        var row = SeedData.Exercises.Single(e => e.Name == "Langhantelrudern").Id;
        var w = await app.WorkoutService.StartAsync();
        var b = await app.WorkoutService.AddExerciseAsync(w, bench);
        await app.WorkoutService.UpdateSetAsync(w, b.Sets[0], 40, 10, null);
        await app.WorkoutService.CycleSetTypeAsync(w, b.Sets[0]); // warm-up
        var s2 = await app.WorkoutService.AddSetAsync(w, b); s2.Type = SetType.Working; await app.WorkoutService.UpdateSetAsync(w, s2, 80, 6, null);
        await app.WorkoutService.CopyLastSetAsync(w, b);
        await app.WorkoutService.AddExerciseAsync(w, row);
        await app.WorkoutService.FinishAsync(w, keepUncompleted: true);

        var plan = await app.TemplateService.CreateFromWorkoutAsync(w.Id, "Oberkörper");

        Assert.Equal("Oberkörper", plan.Name);
        Assert.Equal([bench, row], plan.Exercises.OrderBy(e => e.Order).Select(e => e.ExerciseId));
        var be = plan.Exercises.Single(e => e.ExerciseId == bench);
        Assert.Equal((2, 6), (be.Sets, be.TargetReps)); // warm-up not counted
        Assert.Single(await app.TemplateService.GetAllAsync());
    }

    [Fact]
    public async Task Duplicate_name_is_rejected()
    {
        var app = await new TestApp().SeededAsync();
        var w = await app.WorkoutService.StartAsync();
        await app.WorkoutService.AddExerciseAsync(w, SeedData.Exercises[0].Id);
        await app.WorkoutService.FinishAsync(w, keepUncompleted: true);
        await app.TemplateService.CreateFromWorkoutAsync(w.Id, "A");
        await Assert.ThrowsAsync<ValidationException>(() => app.TemplateService.CreateFromWorkoutAsync(w.Id, "a"));
    }
}

public class ExerciseNotesTests
{
    [Fact]
    public void Notes_are_limited()
    {
        Assert.Empty(ExerciseValidator.Validate(new Exercise { Name = "X", Notes = "Sitz 4" }, []));
        Assert.Single(ExerciseValidator.Validate(new Exercise { Name = "X", Notes = new string('a', 501) }, []));
    }
}

public class RecommendationTests
{
    private static readonly DateTime Now = new(2026, 11, 30, 18, 0, 0);

    [Fact]
    public void Suggests_plan_with_best_recovered_muscles()
    {
        var push = new WorkoutTemplate { Name = "Push", Exercises = [new TemplateExercise { ExerciseId = Bench.Id }] };
        var legs = new WorkoutTemplate { Name = "Beine", Exercises = [new TemplateExercise { ExerciseId = Squat.Id }] };
        var w = Workout(Now.AddHours(-2), Squat, (100, 5), (100, 5), (100, 5), (100, 5), (100, 5), (100, 5));
        var recovery = MuscleRecovery.Compute([w], All, Now);
        var rec = TrainingRecommendation.Suggest([legs, push], recovery, All)!;
        Assert.Equal("Push", rec.Plan.Name);
        Assert.Equal(100, rec.RecoveryPercent);
    }

    [Fact]
    public void No_plans_gives_null() => Assert.Null(TrainingRecommendation.Suggest([], MuscleRecovery.Compute([], All, Now), All));
}
