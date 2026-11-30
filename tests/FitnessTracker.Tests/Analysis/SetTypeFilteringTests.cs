using System.Text.Json;
using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class SetTypeFilteringTests
{
    private static Workout BenchWithWarmup(SetType firstType = SetType.Warmup, bool firstCompleted = true)
    {
        var w = Workout(Day(2026, 3, 1), Bench, (40, 10), (100, 5));
        w.Exercises[0].Sets[0].Type = firstType;
        w.Exercises[0].Sets[0].IsCompleted = firstCompleted;
        return w;
    }

    [Fact]
    public void Legacy_json_without_new_fields_is_completed_working()
    {
        var json = "{\"id\":\"6f1c1f2e-0000-4000-8000-000000000001\",\"order\":0,\"weightKg\":100,\"reps\":5}";
        var set = JsonSerializer.Deserialize<SetEntry>(json, JsonDefaults.Options)!;
        Assert.True(set.IsCompleted);
        Assert.Equal(SetType.Working, set.Type);
        Assert.True(set.CountsForStats);
    }

    [Fact]
    public void New_set_defaults_are_completed_working()
    {
        var set = new SetEntry();
        Assert.True(set.IsCompleted);
        Assert.Equal(SetType.Working, set.Type);
    }

    [Fact]
    public void Warmups_excluded_from_sessions_volume_and_records()
    {
        var w = BenchWithWarmup();
        var session = Assert.Single(Sessions.ForExercise([w], Bench.Id));
        Assert.Single(session.Sets);
        Assert.Equal(Math.Round(100m * (1 + 5m / 30), 6), Math.Round(session.BestEstimatedOneRepMax, 6));
        Assert.Equal(500m, VolumeAnalyzer.WorkoutVolume(w));
        Assert.Equal(5, PersonalRecordAnalyzer.GetRecords([w], Bench.Id)!.MostReps.Reps);
    }

    [Fact]
    public void Uncompleted_sets_excluded()
    {
        var w = BenchWithWarmup(SetType.Working, firstCompleted: false);
        Assert.Equal(500m, VolumeAnalyzer.WorkoutVolume(w));
        Assert.Equal(5, PersonalRecordAnalyzer.GetRecords([w], Bench.Id)!.MostReps.Reps);
    }

    [Fact]
    public void Drop_sets_count()
    {
        var w = BenchWithWarmup(SetType.Drop);
        Assert.Equal(900m, VolumeAnalyzer.WorkoutVolume(w));
    }

    [Fact]
    public void Workout_with_only_warmups_has_no_session()
    {
        var w = Workout(Day(2026, 3, 1), Bench, (40, 10));
        w.Exercises[0].Sets[0].Type = SetType.Warmup;
        Assert.Empty(Sessions.ForExercise([w], Bench.Id));
        Assert.Null(PersonalRecordAnalyzer.GetRecords([w], Bench.Id));
    }

    [Fact]
    public void All_sets_view_keeps_warmups_for_positioning()
    {
        var w = BenchWithWarmup();
        var session = Assert.Single(Sessions.ForExercise([w], Bench.Id, statsOnly: false));
        Assert.Equal(2, session.Sets.Count);
    }

    [Fact]
    public void Weekly_muscle_volume_excludes_warmups()
    {
        var w = BenchWithWarmup();
        w.StartedAt = Day(2026, 11, 24); w.CompletedAt = w.StartedAt.AddHours(1);
        var weeks = VolumeAnalyzer.WeeklyVolumeByMuscleGroup([w], All, new DateOnly(2026, 11, 26), 1);
        Assert.Equal(500m, weeks[0].VolumeByMuscleGroup[MuscleGroup.Chest]);
    }

    [Fact]
    public void ByExercise_index_matches_ForExercise_for_every_exercise()
    {
        var ws = new List<Workout>
        {
            Workout(Day(2026, 3, 8), (Bench, [(100m, 5)]), (Squat, [(140m, 3)]), (Bench, [(60m, 10)])),
            Workout(Day(2026, 3, 1), Bench, (90, 5)),
            Workout(Day(2026, 3, 2), PullUp, (0, 8)).InProgress(),
            BenchWithWarmup(),
        };
        var index = Sessions.ByExercise(ws);
        foreach (var id in new[] { Bench.Id, Squat.Id, PullUp.Id })
        {
            var expected = Sessions.ForExercise(ws, id);
            var actual = index.GetValueOrDefault(id) ?? [];
            Assert.Equal(expected.Select(x => (x.WorkoutId, x.Sets.Count, x.Volume)), actual.Select(x => (x.WorkoutId, x.Sets.Count, x.Volume)));
        }
    }
}
