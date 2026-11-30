using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public static class GoalForecast
{
    public const int LookbackDays = 90;
    public const int MaxDays = 730;

    /// <summary>
    /// Estimated date the goal is reached at the recent pace (trend of the last 90 days).
    /// Null when already reached, not moving toward the target, too little data, more than two
    /// years away, or for goal types without a trend (workouts per week).
    /// </summary>
    public static DateOnly? Estimate(Goal goal, IReadOnlyList<Workout> workouts, IReadOnlyList<BodyMeasurement> measurements, DateOnly today)
    {
        if (GoalProgress.Evaluate(goal, workouts, measurements, today).Reached) return null;
        var from = today.AddDays(-LookbackDays);

        IReadOnlyList<(DateOnly, decimal)> series = goal.Type switch
        {
            GoalType.ExerciseOneRepMax when goal.ExerciseId is { } id =>
                ProgressionAnalyzer.MetricHistory(workouts, id, ExerciseMetric.EstimatedOneRepMax, from).Select(p => (p.Date, p.Value)).ToList(),
            GoalType.ExerciseHeaviest when goal.ExerciseId is { } id =>
                ProgressionAnalyzer.MetricHistory(workouts, id, ExerciseMetric.TopWeight, from).Select(p => (p.Date, p.Value)).ToList(),
            GoalType.BodyWeight =>
                measurements.Where(m => m.WeightKg is not null && m.Date >= from).Select(m => (m.Date, m.WeightKg!.Value)).ToList(),
            _ => [],
        };

        var trend = Trend.Fit(series);
        if (trend is null) return null;

        var decreasing = goal.TargetValue < goal.StartValue || (goal.TargetValue == goal.StartValue && goal.Type == GoalType.BodyWeight);
        if (decreasing ? trend.SlopePerDay >= 0 : trend.SlopePerDay <= 0) return null;

        var days = (double)((goal.TargetValue - trend.ValueAt(today)) / trend.SlopePerDay);
        if (days > MaxDays) return null;
        return today.AddDays(Math.Max(0, (int)Math.Ceiling(days)));
    }
}
