using FitnessTracker.Core.Analysis;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class ProgressionAnalyzerTests
{
    [Fact]
    public void History_is_best_set_per_session_in_chronological_order()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 3, 8), Bench, (100, 5), (100, 4)),
            Workout(Day(2026, 3, 1), Bench, (90, 5), (95, 3)),
        };

        var history = ProgressionAnalyzer.EstimatedOneRepMaxHistory(workouts, Bench.Id);

        Assert.Collection(history,
            p => { Assert.Equal(new DateOnly(2026, 3, 1), p.Date); Assert.Equal(105m, p.EstimatedOneRepMaxKg); },
            p => { Assert.Equal(new DateOnly(2026, 3, 8), p.Date); Assert.Equal(116.67m, p.EstimatedOneRepMaxKg); });
    }

    [Fact]
    public void History_ignores_other_exercises_and_in_progress_workouts()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 3, 1), Squat, (140, 5)),
            Workout(Day(2026, 3, 2), Bench, (80, 5)).InProgress(),
            Workout(Day(2026, 3, 3), Bench, (80, 1)),
        };

        var history = ProgressionAnalyzer.EstimatedOneRepMaxHistory(workouts, Bench.Id);

        Assert.Single(history);
        Assert.Equal(80m, history[0].EstimatedOneRepMaxKg);
    }

    [Fact]
    public void Same_exercise_twice_in_one_workout_is_one_session()
    {
        var w = Workout(Day(2026, 3, 1), (Bench, [(100m, 3)]), (Squat, [(100m, 5)]), (Bench, [(80m, 10)]));

        var sessions = Sessions.ForExercise([w], Bench.Id);

        Assert.Single(sessions);
        Assert.Equal(2, sessions[0].Sets.Count);
        Assert.Equal(1100m, sessions[0].Volume);
    }

    [Fact]
    public void History_is_empty_for_unknown_exercise()
    {
        Assert.Empty(ProgressionAnalyzer.EstimatedOneRepMaxHistory([Workout(Day(2026, 1, 1), Bench, (50, 5))], Guid.NewGuid()));
    }
}
