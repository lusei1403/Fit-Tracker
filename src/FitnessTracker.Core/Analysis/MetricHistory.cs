using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public enum ExerciseMetric
{
    EstimatedOneRepMax,
    TopWeight,
    Volume,
    TotalReps,
}

/// <param name="IsRecord">Strictly above every earlier session of the exercise (the first session never is).</param>
public sealed record MetricValue(DateOnly Date, Guid WorkoutId, decimal Value, bool IsRecord);


public static class MetricHistoryExtensions
{
    public static decimal ValueOf(ExerciseSession s, ExerciseMetric metric) => metric switch
    {
        ExerciseMetric.EstimatedOneRepMax => Math.Round(s.BestEstimatedOneRepMax, 2),
        ExerciseMetric.TopWeight => s.Sets.Max(x => x.WeightKg),
        ExerciseMetric.Volume => s.Volume,
        _ => s.Sets.Sum(x => x.Reps),
    };
}
