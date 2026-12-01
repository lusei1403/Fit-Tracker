using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Sparkline">e1RM of up to the last 12 sessions in the range, oldest first.</param>
/// <param name="ChangePercent">Change of e1RM from the first to the last session in the range.</param>
public sealed record ExerciseCard(
    Exercise Exercise, DateOnly LastTrained, decimal CurrentE1Rm,
    IReadOnlyList<decimal> Sparkline, decimal? ChangePercent, bool IsStagnant);

public static class ExerciseOverview
{
    public const int SparklineLength = 12;

    /// <summary>One card per exercise trained in the range, most recently trained first.</summary>
    public static IReadOnlyList<ExerciseCard> Build(
        IReadOnlyList<Workout> workouts, IEnumerable<Exercise> exercises, TimeRange range, DateOnly today) =>
        Build(Sessions.ByExercise(workouts), exercises, range, today);

    /// <param name="index">A prebuilt <see cref="Sessions.ByExercise"/> index.</param>
    public static IReadOnlyList<ExerciseCard> Build(
        IReadOnlyDictionary<Guid, IReadOnlyList<ExerciseSession>> index, IEnumerable<Exercise> exercises, TimeRange range, DateOnly today)
    {
        var from = TimeRanges.From(range, today);
        var cards = new List<ExerciseCard>();
        foreach (var ex in exercises)
        {
            if (!index.TryGetValue(ex.Id, out var sessions)) continue;
            var points = ProgressionAnalyzer.MetricHistory(sessions, ExerciseMetric.EstimatedOneRepMax, from);
            if (points.Count == 0) continue;
            var first = points[0].Value;
            var last = points[^1].Value;
            decimal? change = points.Count >= 2 && first > 0 ? Math.Round((last - first) / first * 100m, 1) : null;
            cards.Add(new ExerciseCard(
                ex, points[^1].Date, last,
                points.TakeLast(SparklineLength).Select(p => p.Value).ToList(),
                change,
                StagnationDetector.Analyze(sessions).IsStagnant));
        }
        return cards.OrderByDescending(c => c.LastTrained).ThenBy(c => c.Exercise.Name).ToList();
    }
}
