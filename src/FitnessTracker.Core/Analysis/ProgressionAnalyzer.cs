using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public sealed record OneRepMaxPoint(DateOnly Date, Guid WorkoutId, decimal EstimatedOneRepMaxKg);

public static class ProgressionAnalyzer
{
    /// <summary>Best estimated 1RM of each session, oldest first, for a line chart.</summary>
    public static IReadOnlyList<OneRepMaxPoint> EstimatedOneRepMaxHistory(IEnumerable<Workout> workouts, Guid exerciseId) =>
        Sessions.ForExercise(workouts, exerciseId)
            .Select(s => new OneRepMaxPoint(s.Date, s.WorkoutId, Math.Round(s.BestEstimatedOneRepMax, 2)))
            .ToList();
}
