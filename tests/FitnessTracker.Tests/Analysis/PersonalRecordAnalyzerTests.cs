using FitnessTracker.Core.Analysis;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class PersonalRecordAnalyzerTests
{
    [Fact]
    public void Records_pick_heaviest_best_1rm_and_most_reps()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 3, 1), Bench, (100, 3), (80, 12)),
            Workout(Day(2026, 3, 8), Bench, (105, 1), (95, 6)),
        };

        var r = PersonalRecordAnalyzer.GetRecords(workouts, Bench.Id)!;

        Assert.Equal(105m, r.HeaviestWeight.WeightKg);
        Assert.Equal(new DateOnly(2026, 3, 8), r.HeaviestWeight.Date);
        Assert.Equal(12, r.MostReps.Reps);
        Assert.Equal(80m, r.MostReps.WeightKg);
        // 80×12 → 112.0, 95×6 → 114.0, 100×3 → 110.0
        Assert.Equal(95m, r.BestEstimatedOneRepMax.WeightKg);
        Assert.Equal(114m, r.BestEstimatedOneRepMax.EstimatedOneRepMaxKg);
    }

    [Fact]
    public void Ties_prefer_more_reps_for_weight_and_more_weight_for_reps()
    {
        var workouts = new[] { Workout(Day(2026, 3, 1), Bench, (100, 3), (100, 5), (60, 10), (70, 10)) };

        var r = PersonalRecordAnalyzer.GetRecords(workouts, Bench.Id)!;

        Assert.Equal(5, r.HeaviestWeight.Reps);
        Assert.Equal(70m, r.MostReps.WeightKg);
    }

    [Fact]
    public void Records_are_null_without_data()
    {
        Assert.Null(PersonalRecordAnalyzer.GetRecords([Workout(Day(2026, 3, 1), Squat, (100, 5))], Bench.Id));
    }

    [Fact]
    public void Events_exclude_first_session_and_only_count_strict_improvements()
    {
        var w1 = Workout(Day(2026, 3, 1), Bench, (100, 5));
        var w2 = Workout(Day(2026, 3, 8), Bench, (100, 5));  // equal → no PR
        var w3 = Workout(Day(2026, 3, 15), Bench, (102.5m, 5)); // weight + 1RM PR
        var w4 = Workout(Day(2026, 3, 22), Bench, (60, 8));  // more reps PR only

        var events = PersonalRecordAnalyzer.GetRecordEvents([w1, w2, w3, w4]);

        Assert.Collection(events,
            e => { Assert.Equal(RecordType.MostReps, e.Type); Assert.Equal(8m, e.Value); Assert.Equal(5m, e.PreviousValue); Assert.Equal(w4.Id, e.Set.WorkoutId); },
            e => { Assert.Equal(RecordType.HeaviestWeight, e.Type); Assert.Equal(102.5m, e.Value); Assert.Equal(100m, e.PreviousValue); },
            e => { Assert.Equal(RecordType.BestEstimatedOneRepMax, e.Type); Assert.Equal(119.58m, e.Value); });
    }

    [Fact]
    public void Events_cover_multiple_exercises_and_skip_in_progress()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 3, 1), (Bench, [(100m, 5)]), (Squat, [(140m, 5)])),
            Workout(Day(2026, 3, 8), (Bench, [(100m, 5)]), (Squat, [(150m, 5)])),
            Workout(Day(2026, 3, 9), Bench, (200, 5)).InProgress(),
        };

        var events = PersonalRecordAnalyzer.GetRecordEvents(workouts);

        Assert.All(events, e => Assert.Equal(Squat.Id, e.ExerciseId));
        Assert.Equal(2, events.Count); // heaviest + e1RM (reps equal)
    }
}
