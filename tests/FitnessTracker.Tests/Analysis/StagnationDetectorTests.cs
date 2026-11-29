using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class StagnationDetectorTests
{
    private static IEnumerable<Workout> BenchSessions(params decimal[] weightsFor5Reps) =>
        weightsFor5Reps.Select((w, i) => Workout(Day(2026, 1, 1).AddDays(i * 3), Bench, (w, 5)));

    [Fact]
    public void Flags_when_last_four_sessions_do_not_beat_earlier_best()
    {
        var result = StagnationDetector.Analyze(BenchSessions(90, 100, 100, 97.5m, 100, 95), Bench.Id);

        Assert.True(result.IsStagnant);
        Assert.Equal(6, result.SessionCount);
        Assert.Equal(116.67m, result.BestBeforeWindowKg);
        Assert.Equal(116.67m, result.BestInWindowKg);
    }

    [Fact]
    public void Not_stagnant_when_any_recent_session_improves()
    {
        var result = StagnationDetector.Analyze(BenchSessions(100, 100, 100, 100, 102.5m), Bench.Id);
        Assert.False(result.IsStagnant);
    }

    [Fact]
    public void Not_stagnant_when_steadily_progressing()
    {
        Assert.False(StagnationDetector.Analyze(BenchSessions(80, 82.5m, 85, 87.5m, 90, 92.5m), Bench.Id).IsStagnant);
    }

    [Fact]
    public void Needs_at_least_five_sessions()
    {
        var result = StagnationDetector.Analyze(BenchSessions(100, 100, 100, 100), Bench.Id);
        Assert.False(result.IsStagnant);
        Assert.Equal(4, result.SessionCount);
        Assert.Null(result.BestBeforeWindowKg);
    }

    [Fact]
    public void Exactly_five_flat_sessions_is_stagnant()
    {
        Assert.True(StagnationDetector.Analyze(BenchSessions(100, 100, 100, 100, 100), Bench.Id).IsStagnant);
    }

    [Fact]
    public void Bodyweight_sessions_at_zero_kg_are_ignored()
    {
        var workouts = Enumerable.Range(0, 6).Select(i => Workout(Day(2026, 1, 1).AddDays(i), PullUp, (0, 10)));
        Assert.False(StagnationDetector.Analyze(workouts, PullUp.Id).IsStagnant);
    }

    [Fact]
    public void Custom_window_is_respected()
    {
        var workouts = BenchSessions(100, 100, 100).ToList();
        Assert.True(StagnationDetector.Analyze(workouts, Bench.Id, window: 2).IsStagnant);
        Assert.Throws<ArgumentOutOfRangeException>(() => StagnationDetector.Analyze(workouts, Bench.Id, 0));
    }

    [Fact]
    public void StagnantExercises_lists_only_flagged_ids()
    {
        var workouts = BenchSessions(100, 100, 100, 100, 100)
            .Concat(Enumerable.Range(0, 5).Select(i => Workout(Day(2026, 2, 1).AddDays(i), Squat, (100 + i * 5, 5))));
        Assert.Equal([Bench.Id], StagnationDetector.StagnantExercises(workouts));
    }
}
