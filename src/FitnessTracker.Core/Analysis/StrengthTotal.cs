using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Relative">Total ÷ body weight (latest measurement on or before the date), if known.</param>
public sealed record StrengthPoint(DateOnly Date, decimal TotalKg, decimal? Relative);

public static class StrengthTotal
{
    /// <summary>Seeded Bankdrücken, Kniebeuge, Kreuzheben.</summary>
    public static readonly IReadOnlyList<Guid> BigThree =
    [
        Guid.Parse("0b6f6a4e-0001-4000-8000-000000000001"),
        Guid.Parse("0b6f6a4e-0001-4000-8000-000000000004"),
        Guid.Parse("0b6f6a4e-0001-4000-8000-000000000007"),
    ];

    /// <summary>
    /// Sum of each lift's best e1RM so far, at every completed session that trained one of the lifts,
    /// starting once all lifts have data.
    /// </summary>
    public static IReadOnlyList<StrengthPoint> History(
        IEnumerable<Workout> workouts, IEnumerable<BodyMeasurement> measurements, IReadOnlyList<Guid> liftIds)
    {
        var weights = measurements.Where(m => m.WeightKg is not null).OrderBy(m => m.Date).ToList();
        var best = new Dictionary<Guid, decimal>();
        var points = new List<StrengthPoint>();

        foreach (var w in workouts.Where(w => w.IsCompleted).OrderBy(w => w.StartedAt))
        {
            var touched = false;
            foreach (var we in w.Exercises.Where(e => liftIds.Contains(e.ExerciseId)))
            {
                var e1 = we.Sets.Where(s => s.CountsForStats).Select(s => OneRepMax.Epley(s.WeightKg, s.Reps)).DefaultIfEmpty(0).Max();
                if (e1 <= 0) continue;
                touched = true;
                best[we.ExerciseId] = Math.Max(best.GetValueOrDefault(we.ExerciseId), e1);
            }
            if (!touched || liftIds.Any(id => !best.ContainsKey(id))) continue;

            var total = Math.Round(liftIds.Sum(id => best[id]), 2);
            var bw = weights.LastOrDefault(m => m.Date <= w.Date)?.WeightKg;
            points.Add(new StrengthPoint(w.Date, total, bw is > 0 ? total / bw.Value : null));
        }
        return points;
    }
}
