using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class MuscleRecoveryTests
{
    private static readonly Exercise Curl = new() { Id = Guid.NewGuid(), Name = "Curl", MuscleGroup = MuscleGroup.Biceps };
    private static readonly Exercise Burpee = new() { Id = Guid.NewGuid(), Name = "Burpee", MuscleGroup = MuscleGroup.FullBody };
    private static readonly Exercise[] Ex = [.. All, Curl, Burpee];

    /// <summary>A workout that ended exactly <paramref name="hoursAgo"/> before <see cref="Now"/>.</summary>
    private static readonly DateTime Now = new(2026, 11, 30, 18, 0, 0);
    private static Workout Done(double hoursAgo, Exercise ex, int sets, decimal? rpe = null)
    {
        var w = Workout(Now.AddHours(-hoursAgo - 1), ex, Enumerable.Repeat((80m, 5), sets).ToArray());
        if (rpe is { } r) w.Exercises[0].Sets.ForEach(s => s.Rpe = r);
        return w;
    }

    private static MuscleRecoveryState Of(IReadOnlyList<MuscleRecoveryState> list, MuscleGroup m) => list.Single(x => x.Muscle == m);

    [Fact]
    public void Untrained_muscles_are_fully_recovered()
    {
        var list = MuscleRecovery.Compute([], Ex, Now);
        Assert.Equal(10, list.Count); // every group except FullBody
        Assert.All(list, x => { Assert.Equal(100, x.Percent); Assert.Null(x.ReadyAt); Assert.Equal(RecoveryStatus.Recovered, x.Status); });
    }

    [Fact]
    public void Six_sets_just_now_is_fully_fatigued_and_ready_after_about_65_hours()
    {
        var chest = Of(MuscleRecovery.Compute([Done(0, Bench, 6)], Ex, Now), MuscleGroup.Chest);
        Assert.Equal(0, chest.Percent);
        Assert.Equal(RecoveryStatus.Fatigued, chest.Status);
        Assert.Equal(Now.AddHours(65), chest.ReadyAt);
        Assert.Equal(Now, chest.LastTrained);
    }

    [Fact]
    public void Small_muscle_recovers_faster_and_partial_volume_counts_partially()
    {
        var biceps = Of(MuscleRecovery.Compute([Done(24, Curl, 3)], Ex, Now), MuscleGroup.Biceps);
        Assert.Equal(75, biceps.Percent); // load 0.5 × (1 − 24/48)
        Assert.Equal(RecoveryStatus.Partial, biceps.Status);
    }

    [Fact]
    public void Old_training_no_longer_counts()
    {
        Assert.Equal(100, Of(MuscleRecovery.Compute([Done(80, Bench, 6)], Ex, Now), MuscleGroup.Chest).Percent);
    }

    [Fact]
    public void Sessions_add_up_and_hard_sets_count_more()
    {
        var two = Of(MuscleRecovery.Compute([Done(0, Curl, 2), Done(0, Curl, 2)], Ex, Now), MuscleGroup.Biceps);
        Assert.Equal(33, two.Percent); // 4 sets → load 0.667
        var hard = Of(MuscleRecovery.Compute([Done(0, Curl, 2, rpe: 9.5m)], Ex, Now), MuscleGroup.Biceps);
        Assert.Equal(58, hard.Percent); // 2 × 1.25 = 2.5 sets → 0.4167
    }

    [Fact]
    public void Full_body_counts_half_for_every_muscle()
    {
        var list = MuscleRecovery.Compute([Done(0, Burpee, 6)], Ex, Now);
        Assert.All(list, x => Assert.Equal(50, x.Percent));
    }

    [Fact]
    public void Warmups_and_unfinished_workouts_are_ignored()
    {
        var w = Done(0, Bench, 6);
        w.Exercises[0].Sets.ForEach(s => s.Type = SetType.Warmup);
        var open = Done(0, Squat, 6).InProgress();
        var list = MuscleRecovery.Compute([w, open], Ex, Now);
        Assert.Equal(100, Of(list, MuscleGroup.Chest).Percent);
        Assert.Equal(100, Of(list, MuscleGroup.Quadriceps).Percent);
    }

    [Theory]
    [InlineData(95, RecoveryStatus.Recovered)]
    [InlineData(90, RecoveryStatus.Recovered)]
    [InlineData(89, RecoveryStatus.Partial)]
    [InlineData(50, RecoveryStatus.Partial)]
    [InlineData(49, RecoveryStatus.Fatigued)]
    public void Status_thresholds(int percent, RecoveryStatus expected) => Assert.Equal(expected, MuscleRecovery.StatusOf(percent));
}

public class PeriodSummaryTests
{
    [Fact]
    public void Summary_of_range_with_previous_period()
    {
        var w = new[]
        {
            Workout(Day(2026, 11, 20), Bench, (100, 5), (100, 5)),
            Workout(Day(2026, 11, 25), Bench, (102.5m, 5)),       // record
            Workout(Day(2026, 10, 25), Squat, (100, 5)),           // previous 4 weeks
        };
        var s = PeriodSummary.For(w, TimeRange.Weeks4, new DateOnly(2026, 11, 30));
        Assert.Equal(2, s.Workouts);
        Assert.Equal(3, s.Sets);
        Assert.Equal(1512.5m, s.VolumeKg);
        Assert.Equal(1, s.Records);
        Assert.Equal(TimeSpan.FromHours(1), s.AverageDuration);
        Assert.NotNull(s.Previous);
        Assert.Equal(1, s.Previous!.Workouts);
    }

    [Fact]
    public void All_time_has_no_previous_period()
    {
        var s = PeriodSummary.For([Workout(Day(2026, 1, 1), Bench, (50, 5))], TimeRange.All, new DateOnly(2026, 11, 30));
        Assert.Equal(1, s.Workouts);
        Assert.Null(s.Previous);
    }

    [Fact]
    public void Region_shares_add_up_to_one_hundred()
    {
        var w = new[] { Workout(Day(2026, 11, 20), (Bench, [(100m, 5), (100m, 5), (100m, 5)]), (Squat, [(100m, 5)])) };
        var shares = PeriodSummary.RegionShares(w, All, TimeRange.Weeks4, new DateOnly(2026, 11, 30));
        Assert.Equal(75m, shares.Single(x => x.Region == BodyRegion.Brust).Percent);
        Assert.Equal(25m, shares.Single(x => x.Region == BodyRegion.Beine).Percent);
        Assert.Equal(100m, shares.Sum(x => x.Percent));
        Assert.DoesNotContain(shares, x => x.Sets == 0);
    }
}
