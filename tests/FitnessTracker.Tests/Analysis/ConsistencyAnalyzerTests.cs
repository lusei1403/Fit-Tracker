using FitnessTracker.Core.Analysis;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class ConsistencyAnalyzerTests
{
    private static readonly DateOnly Today = new(2026, 11, 26); // Thursday, week of Mon 23rd

    [Fact]
    public void Counts_completed_workouts_in_current_week()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 11, 23), Bench, (50, 5)),
            Workout(Day(2026, 11, 25), Bench, (50, 5)),
            Workout(Day(2026, 11, 26), Bench, (50, 5)).InProgress(),
            Workout(Day(2026, 11, 22), Bench, (50, 5)),
        };
        Assert.Equal(2, ConsistencyAnalyzer.WorkoutsInWeek(workouts, Today));
    }

    [Fact]
    public void Streak_counts_consecutive_weeks_including_current()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 11, 24), Bench, (50, 5)),
            Workout(Day(2026, 11, 17), Bench, (50, 5)),
            Workout(Day(2026, 11, 16), Bench, (50, 5)),
            Workout(Day(2026, 11, 9), Bench, (50, 5)),
            Workout(Day(2026, 10, 20), Bench, (50, 5)), // gap before this
        };
        Assert.Equal(3, ConsistencyAnalyzer.WeeklyStreak(workouts, Today));
    }

    [Fact]
    public void Streak_survives_while_current_week_has_no_workout_yet()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 11, 20), Bench, (50, 5)),
            Workout(Day(2026, 11, 13), Bench, (50, 5)),
        };
        Assert.Equal(2, ConsistencyAnalyzer.WeeklyStreak(workouts, Today));
    }

    [Fact]
    public void Streak_is_zero_after_a_missed_week()
    {
        var workouts = new[] { Workout(Day(2026, 11, 10), Bench, (50, 5)) };
        Assert.Equal(0, ConsistencyAnalyzer.WeeklyStreak(workouts, Today));
        Assert.Equal(0, ConsistencyAnalyzer.WeeklyStreak([], Today));
    }
}
