using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Percent">0–100, progress from the start value toward the target.</param>
public sealed record GoalStatus(decimal Current, decimal Percent, bool Reached);

public static class GoalProgress
{
    /// <summary>The goal's metric right now (kg, or workouts this week).</summary>
    public static decimal CurrentValue(
        Goal goal, IReadOnlyList<Workout> workouts, IReadOnlyList<BodyMeasurement> measurements, DateOnly today) =>
        goal.Type switch
        {
            GoalType.ExerciseOneRepMax => goal.ExerciseId is { } e
                ? PersonalRecordAnalyzer.GetRecords(workouts, e)?.BestEstimatedOneRepMax.EstimatedOneRepMaxKg ?? 0m : 0m,
            GoalType.ExerciseHeaviest => goal.ExerciseId is { } e
                ? PersonalRecordAnalyzer.GetRecords(workouts, e)?.HeaviestWeight.WeightKg ?? 0m : 0m,
            GoalType.BodyWeight => measurements.Where(m => m.WeightKg is not null).MaxBy(m => m.Date)?.WeightKg ?? goal.StartValue,
            GoalType.WorkoutsPerWeek => ConsistencyAnalyzer.WorkoutsInWeek(workouts, today),
            _ => 0m,
        };

    public static GoalStatus Evaluate(
        Goal goal, IReadOnlyList<Workout> workouts, IReadOnlyList<BodyMeasurement> measurements, DateOnly today)
    {
        var current = Math.Round(CurrentValue(goal, workouts, measurements, today), 2);
        var start = goal.Type == GoalType.WorkoutsPerWeek ? 0m : goal.StartValue;
        var target = goal.TargetValue;

        // Losing body weight is the usual direction when start and target are equal.
        var decreasing = target < start || (target == start && goal.Type == GoalType.BodyWeight);
        var reached = decreasing ? current <= target : current >= target;

        decimal percent;
        if (target == start) percent = reached ? 100m : 0m;
        else percent = Math.Clamp((current - start) / (target - start) * 100m, 0m, 100m);

        return new GoalStatus(current, Math.Round(percent, 1), reached);
    }
}
