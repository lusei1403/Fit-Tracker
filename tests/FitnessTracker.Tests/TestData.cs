using FitnessTracker.Core.Models;

namespace FitnessTracker.Tests;

/// <summary>Terse builders for test workouts.</summary>
internal static class TestData
{
    public static readonly Exercise Bench = new() { Id = Guid.NewGuid(), Name = "Bench Press", MuscleGroup = MuscleGroup.Chest, Equipment = Equipment.Barbell };
    public static readonly Exercise Squat = new() { Id = Guid.NewGuid(), Name = "Squat", MuscleGroup = MuscleGroup.Quadriceps, Equipment = Equipment.Barbell };
    public static readonly Exercise PullUp = new() { Id = Guid.NewGuid(), Name = "Pull-Up", MuscleGroup = MuscleGroup.Back, Equipment = Equipment.Bodyweight };
    public static readonly Exercise[] All = [Bench, Squat, PullUp];

    public static DateTime Day(int year, int month, int day, int hour = 18) => new(year, month, day, hour, 0, 0);

    /// <summary>Completed workout with one exercise. Sets given as (weight, reps).</summary>
    public static Workout Workout(DateTime start, Exercise exercise, params (decimal w, int r)[] sets) =>
        Workout(start, (exercise, sets));

    public static Workout Workout(DateTime start, params (Exercise ex, (decimal w, int r)[] sets)[] entries)
    {
        var w = new Workout { StartedAt = start, CompletedAt = start.AddHours(1) };
        var order = 0;
        foreach (var (ex, sets) in entries)
        {
            var we = new WorkoutExercise { ExerciseId = ex.Id, Order = order++ };
            var i = 0;
            foreach (var (weight, reps) in sets)
                we.Sets.Add(new SetEntry { Order = i++, WeightKg = weight, Reps = reps });
            w.Exercises.Add(we);
        }
        return w;
    }

    public static Workout InProgress(this Workout w)
    {
        w.CompletedAt = null;
        return w;
    }
}
