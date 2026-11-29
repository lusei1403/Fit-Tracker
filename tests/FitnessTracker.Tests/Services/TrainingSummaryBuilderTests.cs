using FitnessTracker.Core.Services;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Services;

public class TrainingSummaryBuilderTests
{
    [Fact]
    public void Summarises_recent_sessions_per_exercise()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 11, 24), (Bench, [(100m, 5)]), (Squat, [(140m, 3)])),
            Workout(Day(2026, 11, 17), Bench, (97.5m, 5)),
            Workout(Day(2025, 1, 1), Bench, (50, 5)), // outside period
        };

        var s = TrainingSummaryBuilder.Build(workouts, All, new DateOnly(2026, 11, 26), weeks: 4);

        Assert.Equal(2, s.WorkoutsInPeriod);
        Assert.Equal(2, s.WeeklyStreak);
        Assert.Equal(4, s.WeeklyVolume.Count);
        var bench = s.Exercises.Single(e => e.Name == "Bench Press");
        Assert.Equal(["97.5x5", "100x5"], bench.Sessions.Select(x => x.Sets));
        Assert.Equal(116.7m, bench.BestEstimatedOneRepMaxKg);
        Assert.False(bench.Stagnant);
    }
}
