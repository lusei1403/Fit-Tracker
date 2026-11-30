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

    /// <summary>
    /// One value per session of the chosen metric, oldest first, from <paramref name="from"/> on (null = all).
    /// Records are judged against the whole history, so the range never invents a record.
    /// </summary>
    public static IReadOnlyList<MetricValue> MetricHistory(
        IEnumerable<Workout> workouts, Guid exerciseId, ExerciseMetric metric, DateOnly? from) =>
        MetricHistory(Sessions.ForExercise(workouts, exerciseId), metric, from);

    /// <summary>Same as above, from already-built sessions (see <see cref="Sessions.ByExercise"/>).</summary>
    public static IReadOnlyList<MetricValue> MetricHistory(IReadOnlyList<ExerciseSession> sessions, ExerciseMetric metric, DateOnly? from)
    {
        var result = new List<MetricValue>();
        decimal? best = null;
        foreach (var session in sessions)
        {
            var value = MetricHistoryExtensions.ValueOf(session, metric);
            var isRecord = best is { } b && value > b;
            best = best is null ? value : Math.Max(best.Value, value);
            if (from is null || session.Date >= from)
                result.Add(new MetricValue(session.Date, session.WorkoutId, value, isRecord));
        }
        return result;
    }
}
