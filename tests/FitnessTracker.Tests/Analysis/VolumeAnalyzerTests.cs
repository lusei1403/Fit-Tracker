using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class VolumeAnalyzerTests
{
    private static readonly DateOnly Today = new(2026, 11, 29); // Sunday; week starts Mon 23rd

    [Fact]
    public void Workout_volume_is_sum_of_weight_times_reps()
    {
        var w = Workout(Day(2026, 11, 23), (Bench, [(100m, 5), (100m, 5)]), (Squat, [(140m, 3)]));
        Assert.Equal(1420m, VolumeAnalyzer.WorkoutVolume(w));
    }

    [Fact]
    public void Weekly_volume_groups_by_week_and_muscle_group()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 11, 23), (Bench, [(100m, 5)]), (Squat, [(100m, 5)])), // this week
            Workout(Day(2026, 11, 29, 23), Bench, (50, 10)),                         // Sunday night, this week
            Workout(Day(2026, 11, 22), Bench, (100, 1)),                             // Sunday, last week
            Workout(Day(2026, 1, 1), Bench, (100, 1)),                               // outside range
        };

        var weeks = VolumeAnalyzer.WeeklyVolumeByMuscleGroup(workouts, All, Today, 4);

        Assert.Equal(4, weeks.Count);
        Assert.Equal(new DateOnly(2026, 11, 2), weeks[0].WeekStart);
        Assert.Equal(new DateOnly(2026, 11, 23), weeks[3].WeekStart);
        Assert.Empty(weeks[0].VolumeByMuscleGroup);
        Assert.Equal(100m, weeks[2].VolumeByMuscleGroup[MuscleGroup.Chest]);
        Assert.Equal(1000m, weeks[3].VolumeByMuscleGroup[MuscleGroup.Chest]);
        Assert.Equal(500m, weeks[3].VolumeByMuscleGroup[MuscleGroup.Quadriceps]);
        Assert.Equal(1500m, weeks[3].Total);
    }

    [Fact]
    public void Weekly_volume_skips_in_progress_unknown_and_zero_volume()
    {
        var workouts = new[]
        {
            Workout(Day(2026, 11, 24), Bench, (100, 5)).InProgress(),
            Workout(Day(2026, 11, 24), new Exercise { Id = Guid.NewGuid() }, (100, 5)),
            Workout(Day(2026, 11, 24), PullUp, (0, 10)),
        };

        var weeks = VolumeAnalyzer.WeeklyVolumeByMuscleGroup(workouts, All, Today, 1);

        Assert.Single(weeks);
        Assert.Empty(weeks[0].VolumeByMuscleGroup);
    }

    [Fact]
    public void Zero_weeks_returns_empty()
    {
        Assert.Empty(VolumeAnalyzer.WeeklyVolumeByMuscleGroup([], All, Today, 0));
    }
}
