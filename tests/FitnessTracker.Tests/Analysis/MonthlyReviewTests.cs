using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class MonthlyReviewTests
{
    [Fact]
    public void Summarises_completed_workouts_of_the_month()
    {
        var a = Workout(Day(2026, 11, 3), (Bench, [(100m, 5), (100m, 5)]), (Squat, [(100m, 5)]));
        var b = Workout(Day(2026, 11, 10), Bench, (102.5m, 5));
        var other = Workout(Day(2026, 10, 30), Squat, (100, 5));
        var open = Workout(Day(2026, 11, 12), Bench, (200, 5)).InProgress();

        var m = MonthlyReview.For([a, b, other, open], All, 2026, 11);

        Assert.Equal(2, m.Workouts);
        Assert.Equal(4, m.Sets);
        Assert.Equal(100m * 5 * 3 + 102.5m * 5, m.VolumeKg);
        Assert.Equal(TimeSpan.FromHours(2), m.Duration);
        Assert.Equal(Bench.Id, m.TopExerciseId);
        Assert.Contains(m.Records, r => r.Type == RecordType.HeaviestWeight && r.Value == 102.5m);
        Assert.NotNull(m.Previous);
        Assert.Equal(1, m.Previous!.Workouts);
        Assert.Null(m.Previous.Previous);
    }

    [Fact]
    public void January_compares_with_previous_december()
    {
        var dec = Workout(Day(2025, 12, 20), Bench, (100, 5));
        var m = MonthlyReview.For([dec], All, 2026, 1);
        Assert.Equal(0, m.Workouts);
        Assert.Null(m.TopExerciseId);
        Assert.Equal(1, m.Previous!.Workouts);
    }

    [Fact]
    public void Warmups_not_counted_as_sets()
    {
        var w = Workout(Day(2026, 11, 3), Bench, (40, 10), (100, 5));
        w.Exercises[0].Sets[0].Type = SetType.Warmup;
        Assert.Equal(1, MonthlyReview.For([w], All, 2026, 11).Sets);
    }
}

public class CalendarMonthTests
{
    [Fact]
    public void November_2026_spans_full_weeks()
    {
        var days = CalendarMonth.Build([], 2026, 11);
        Assert.Equal(42, days.Count);
        Assert.Equal(new DateOnly(2026, 10, 26), days[0].Date);
        Assert.Equal(new DateOnly(2026, 12, 6), days[^1].Date);
        Assert.False(days[0].InMonth);
        Assert.True(days.Single(d => d.Date == new DateOnly(2026, 11, 1)).InMonth);
    }

    [Fact]
    public void Lists_completed_workouts_per_day()
    {
        var a = Workout(Day(2026, 11, 3, 8), Bench, (50, 5));
        var b = Workout(Day(2026, 11, 3, 18), Squat, (50, 5));
        var open = Workout(Day(2026, 11, 4), Bench, (50, 5)).InProgress();
        var days = CalendarMonth.Build([a, b, open], 2026, 11);
        Assert.Equal([a.Id, b.Id], days.Single(d => d.Date == new DateOnly(2026, 11, 3)).WorkoutIds);
        Assert.Empty(days.Single(d => d.Date == new DateOnly(2026, 11, 4)).WorkoutIds);
    }

    [Fact]
    public void Month_starting_on_monday_has_no_leading_days()
    {
        var days = CalendarMonth.Build([], 2026, 6); // 1 June 2026 is a Monday
        Assert.Equal(new DateOnly(2026, 6, 1), days[0].Date);
        Assert.Equal(0, days.Count % 7);
    }
}
