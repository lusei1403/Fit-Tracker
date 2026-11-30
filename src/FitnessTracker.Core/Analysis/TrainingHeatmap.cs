using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Days">Workouts per day, Monday first.</param>
public sealed record HeatWeek(DateOnly Start, int[] Days);

public sealed record Heatmap(IReadOnlyList<HeatWeek> Weeks, int Total, decimal AveragePerWeek);

public static class TrainingHeatmap
{
    /// <summary>The last <paramref name="weeks"/> weeks up to the week of today, oldest first.</summary>
    public static Heatmap Build(IEnumerable<Workout> workouts, DateOnly today, int weeks)
    {
        var first = DateHelpers.StartOfWeek(today).AddDays(-7 * (weeks - 1));
        var list = Enumerable.Range(0, weeks).Select(i => new HeatWeek(first.AddDays(7 * i), new int[7])).ToList();
        var total = 0;
        foreach (var w in workouts.Where(w => w.IsCompleted))
        {
            var offset = w.Date.DayNumber - first.DayNumber;
            if (offset < 0 || offset >= weeks * 7) continue;
            list[offset / 7].Days[offset % 7]++;
            total++;
        }
        return new Heatmap(list, total, weeks == 0 ? 0 : Math.Round((decimal)total / weeks, 2));
    }
}
