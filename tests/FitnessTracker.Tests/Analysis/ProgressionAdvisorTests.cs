using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class ProgressionAdvisorTests
{
    private static readonly Exercise Db = new() { Id = Guid.NewGuid(), Name = "KH", Equipment = Equipment.Dumbbell };
    private static readonly Guid Current = Guid.NewGuid();

    [Fact]
    public void All_target_reps_reached_suggests_increase()
    {
        var h = new[] { Workout(Day(2026, 3, 1), Bench, (80, 5), (80, 5), (80, 5)) };
        var a = ProgressionAdvisor.Advise(h, Bench, Current, 5, WeightUnit.Kg)!;
        Assert.Equal(AdviceKind.Increase, a.Kind);
        Assert.Equal(82.5m, a.SuggestedWeightKg);
        Assert.Equal((80m, 5, 3), (a.LastWeightKg, a.LastReps, a.LastSets));
    }

    [Fact]
    public void Missed_reps_suggests_repeat()
    {
        var h = new[] { Workout(Day(2026, 3, 1), Bench, (80, 5), (80, 5), (80, 4)) };
        var a = ProgressionAdvisor.Advise(h, Bench, Current, 5, WeightUnit.Kg)!;
        Assert.Equal(AdviceKind.Repeat, a.Kind);
        Assert.Equal(80m, a.SuggestedWeightKg);
    }

    [Fact]
    public void Without_target_first_working_set_reps_is_the_target()
    {
        var h = new[] { Workout(Day(2026, 3, 1), Bench, (80, 8), (80, 8)) };
        Assert.Equal(AdviceKind.Increase, ProgressionAdvisor.Advise(h, Bench, Current, null, WeightUnit.Kg)!.Kind);
        var h2 = new[] { Workout(Day(2026, 3, 1), Bench, (80, 8), (80, 7)) };
        Assert.Equal(AdviceKind.Repeat, ProgressionAdvisor.Advise(h2, Bench, Current, null, WeightUnit.Kg)!.Kind);
    }

    [Fact]
    public void Warmups_and_drops_do_not_decide_success()
    {
        var w = Workout(Day(2026, 3, 1), Bench, (40, 3), (80, 5), (60, 2));
        w.Exercises[0].Sets[0].Type = SetType.Warmup;
        w.Exercises[0].Sets[2].Type = SetType.Drop;
        var a = ProgressionAdvisor.Advise([w], Bench, Current, 5, WeightUnit.Kg)!;
        Assert.Equal(AdviceKind.Increase, a.Kind);
        Assert.Equal(82.5m, a.SuggestedWeightKg);
    }

    [Fact]
    public void Dumbbell_increment_is_two_kg()
    {
        var h = new[] { Workout(Day(2026, 3, 1), Db, (26, 10)) };
        Assert.Equal(28m, ProgressionAdvisor.Advise(h, Db, Current, 10, WeightUnit.Kg)!.SuggestedWeightKg);
    }

    [Fact]
    public void Bodyweight_suggests_one_more_rep()
    {
        var h = new[] { Workout(Day(2026, 3, 1), PullUp, (0, 8), (0, 8)) };
        var a = ProgressionAdvisor.Advise(h, PullUp, Current, 8, WeightUnit.Kg)!;
        Assert.Equal(AdviceKind.AddRep, a.Kind);
        Assert.Equal(9, a.SuggestedReps);
        Assert.Equal(0m, a.SuggestedWeightKg);
    }

    [Fact]
    public void Stagnation_suggests_deload_to_ninety_percent()
    {
        var h = Enumerable.Range(0, 5).Select(i => Workout(Day(2026, 3, 1).AddDays(i * 3), Bench, (80, 5))).ToList();
        var a = ProgressionAdvisor.Advise(h, Bench, Current, 5, WeightUnit.Kg)!;
        Assert.Equal(AdviceKind.Deload, a.Kind);
        Assert.Equal(72.5m, a.SuggestedWeightKg);
    }

    [Fact]
    public void No_history_or_only_current_workout_gives_null()
    {
        Assert.Null(ProgressionAdvisor.Advise([], Bench, Current, 5, WeightUnit.Kg));
        var current = Workout(Day(2026, 3, 1), Bench, (80, 5));
        Assert.Null(ProgressionAdvisor.Advise([current], Bench, current.Id, 5, WeightUnit.Kg));
    }

    [Fact]
    public void Pounds_add_five_pounds_on_barbell()
    {
        var kg135 = UnitConverter.ToKg(135, WeightUnit.Lb);
        var h = new[] { Workout(Day(2026, 3, 1), Bench, (kg135, 5)) };
        var a = ProgressionAdvisor.Advise(h, Bench, Current, 5, WeightUnit.Lb)!;
        Assert.Equal(140m, UnitConverter.Display(a.SuggestedWeightKg, WeightUnit.Lb));
    }
}
