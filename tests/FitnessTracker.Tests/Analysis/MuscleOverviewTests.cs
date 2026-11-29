using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class MuscleOverviewTests
{
    private static readonly Exercise Curl = new() { Id = Guid.NewGuid(), Name = "Curl", MuscleGroup = MuscleGroup.Biceps };
    private static readonly Exercise Push = new() { Id = Guid.NewGuid(), Name = "Push", MuscleGroup = MuscleGroup.Triceps };
    private static readonly Exercise Burpee = new() { Id = Guid.NewGuid(), Name = "Burpee", MuscleGroup = MuscleGroup.FullBody };
    private static readonly Exercise[] Ex = [.. All, Curl, Push, Burpee];
    private static readonly DateOnly Thursday = new(2026, 11, 26);

    private static RegionLoad Region(IReadOnlyList<RegionLoad> list, BodyRegion r) => list.Single(x => x.Region == r);

    [Fact]
    public void Biceps_and_triceps_add_up_to_arms()
    {
        var w = Workout(Day(2026, 11, 24), (Curl, [(20m, 10), (20m, 10)]), (Push, [(30m, 12)]));
        var list = MuscleOverview.ForWeek([w], Ex, Thursday);
        Assert.Equal(6, list.Count);
        Assert.Equal(3, Region(list, BodyRegion.Arme).Sets);
        Assert.Equal(0, Region(list, BodyRegion.Brust).Sets);
    }

    [Fact]
    public void Full_body_counts_for_every_region()
    {
        var w = Workout(Day(2026, 11, 24), Burpee, (0, 10));
        Assert.All(MuscleOverview.ForWeek([w], Ex, Thursday), r => Assert.Equal(1, r.Sets));
    }

    [Fact]
    public void Warmups_and_other_weeks_are_not_counted()
    {
        var w = Workout(Day(2026, 11, 24), Bench, (40, 10), (80, 5));
        w.Exercises[0].Sets[0].Type = SetType.Warmup;
        var old = Workout(Day(2026, 11, 22), Bench, (80, 5));
        Assert.Equal(1, Region(MuscleOverview.ForWeek([w, old], Ex, Thursday), BodyRegion.Brust).Sets);
    }

    private static List<Workout> LegHistory(int setsPerWeek) =>
        Enumerable.Range(1, 4).Select(i => Workout(Day(2026, 11, 24).AddDays(-7 * i),
            Squat, Enumerable.Repeat((100m, 5), setsPerWeek).ToArray())).ToList();

    [Fact]
    public void Too_low_when_well_below_own_average_from_thursday()
    {
        var history = LegHistory(5);
        history.Add(Workout(Day(2026, 11, 23), Squat, (100, 5)));
        var legs = Region(MuscleOverview.ForWeek(history, Ex, Thursday), BodyRegion.Beine);
        Assert.Equal(5m, legs.PreviousFourWeekAverage);
        Assert.Equal(1, legs.Sets);
        Assert.True(legs.TooLow);
    }

    [Fact]
    public void Not_flagged_early_in_the_week()
    {
        var legs = Region(MuscleOverview.ForWeek(LegHistory(5), Ex, new DateOnly(2026, 11, 25)), BodyRegion.Beine);
        Assert.False(legs.TooLow);
    }

    [Fact]
    public void Not_flagged_when_rarely_trained()
    {
        var legs = Region(MuscleOverview.ForWeek(LegHistory(3), Ex, Thursday), BodyRegion.Beine);
        Assert.Equal(3m, legs.PreviousFourWeekAverage);
        Assert.False(legs.TooLow);
    }

    [Fact]
    public void Not_flagged_at_forty_percent_or_more()
    {
        var history = LegHistory(5);
        history.Add(Workout(Day(2026, 11, 23), Squat, (100, 5), (100, 5)));
        Assert.False(Region(MuscleOverview.ForWeek(history, Ex, Thursday), BodyRegion.Beine).TooLow);
    }
}
