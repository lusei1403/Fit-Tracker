using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <summary>
/// A position on the rank scale: 0–1 is <see cref="RankTier.Novice"/>, 1–2 Bronze … 6–7 Elite.
/// </summary>
public readonly record struct RankScore(double Value)
{
    public RankTier Tier => (RankTier)Math.Clamp((int)Math.Floor(Value), 0, (int)RankTier.Elite);

    /// <summary>0–1 within the current tier (Elite fills up to its cap).</summary>
    public double Progress => Math.Clamp(Value - (int)Tier, 0, 1);
}

/// <param name="E1RmKg">Best estimated one-rep max of the load moved (body weight included for bodyweight exercises).</param>
/// <param name="Ratio">E1RmKg divided by body weight.</param>
/// <param name="NextTierE1RmKg">E1RmKg needed for the next tier; null at Elite.</param>
public sealed record LiftRank(Guid ExerciseId, decimal E1RmKg, decimal Ratio, RankScore Score, decimal? NextTierE1RmKg, bool BodyweightBased);

/// <param name="Best">The exercise that sets the rank; null when the group was not trained in the look-back window.</param>
public sealed record MuscleRank(MuscleGroup Muscle, RankScore Score, LiftRank? Best);

public sealed record RankReport(RankScore Overall, IReadOnlyList<MuscleRank> Muscles, decimal BodyWeightKg);

/// <summary>
/// Strength ranks relative to body weight. Each exercise has thresholds (e1RM ÷ body weight) for
/// Bronze … Elite; a muscle group takes the rank of its strongest exercise, and the overall rank is the
/// average over all ranked groups, so balanced training ranks higher.
/// </summary>
public static class StrengthRanks
{
    public const int LookbackDays = 365;

    /// <summary>Reps above this count as this many for the e1RM (Epley overestimates long sets).</summary>
    public const int RepCap = 15;

    public static IReadOnlyList<MuscleGroup> RankedMuscles { get; } =
        Enum.GetValues<MuscleGroup>().Where(m => m != MuscleGroup.FullBody).ToList();

    private static Guid Seed(int n) => Guid.Parse($"0b6f6a4e-0001-4000-8000-{n:000000000000}");

    // Thresholds where Bronze, Silver, Gold, Platinum, Diamond and Elite start (e1RM ÷ body weight).
    private static readonly decimal[] Bodyweight = [1.0m, 1.1m, 1.2m, 1.33m, 1.5m, 1.7m];

    private static readonly Dictionary<Guid, decimal[]> ByExercise = new()
    {
        [Seed(1)] = [0.5m, 0.75m, 1.0m, 1.25m, 1.5m, 1.75m],     // bench press
        [Seed(2)] = [0.2m, 0.3m, 0.4m, 0.5m, 0.6m, 0.7m],        // incline dumbbell press (one dumbbell)
        [Seed(4)] = [0.6m, 0.9m, 1.25m, 1.6m, 2.0m, 2.4m],       // squat
        [Seed(5)] = [1.0m, 1.5m, 2.0m, 2.75m, 3.5m, 4.25m],      // leg press
        [Seed(6)] = [0.15m, 0.25m, 0.35m, 0.5m, 0.65m, 0.8m],    // bulgarian split squat (one dumbbell)
        [Seed(7)] = [0.8m, 1.1m, 1.5m, 1.9m, 2.3m, 2.75m],       // deadlift
        [Seed(8)] = [0.6m, 0.85m, 1.15m, 1.45m, 1.8m, 2.1m],     // romanian deadlift
        [Seed(9)] = [0.3m, 0.45m, 0.6m, 0.8m, 1.0m, 1.2m],       // leg curl
        [Seed(10)] = [0.7m, 1.0m, 1.4m, 1.9m, 2.4m, 2.9m],       // hip thrust
        [Seed(11)] = [0.35m, 0.5m, 0.65m, 0.8m, 0.95m, 1.1m],    // overhead press
        [Seed(12)] = [0.05m, 0.08m, 0.11m, 0.15m, 0.19m, 0.23m], // lateral raise (one dumbbell)
        [Seed(13)] = [0.45m, 0.65m, 0.85m, 1.05m, 1.3m, 1.5m],   // barbell row
        [Seed(15)] = [0.45m, 0.65m, 0.85m, 1.05m, 1.25m, 1.45m], // lat pulldown
        [Seed(16)] = [0.45m, 0.65m, 0.85m, 1.05m, 1.25m, 1.45m], // seated cable row
        [Seed(17)] = [0.2m, 0.3m, 0.45m, 0.6m, 0.75m, 0.9m],     // barbell curl
        [Seed(18)] = [0.2m, 0.3m, 0.45m, 0.6m, 0.75m, 0.9m],     // triceps pushdown
        [Seed(19)] = [0.6m, 0.9m, 1.25m, 1.6m, 2.0m, 2.5m],      // standing calf raise
    };

    /// <summary>Static holds logged as seconds, which an e1RM cannot rank.</summary>
    private static readonly HashSet<Guid> Unranked = [Seed(20)]; // plank

    // Own exercises: the muscle group's barbell standard, scaled by equipment.
    private static readonly Dictionary<MuscleGroup, decimal[]> ByMuscle = new()
    {
        [MuscleGroup.Chest] = ByExercise[Seed(1)],
        [MuscleGroup.Back] = ByExercise[Seed(13)],
        [MuscleGroup.Shoulders] = ByExercise[Seed(11)],
        [MuscleGroup.Biceps] = ByExercise[Seed(17)],
        [MuscleGroup.Triceps] = [0.25m, 0.35m, 0.5m, 0.65m, 0.8m, 0.95m],
        [MuscleGroup.Quadriceps] = ByExercise[Seed(4)],
        [MuscleGroup.Hamstrings] = ByExercise[Seed(8)],
        [MuscleGroup.Glutes] = ByExercise[Seed(10)],
        [MuscleGroup.Calves] = ByExercise[Seed(19)],
        [MuscleGroup.Core] = [0.2m, 0.3m, 0.4m, 0.55m, 0.7m, 0.85m],
    };

    private static decimal EquipmentFactor(Equipment e) => e switch
    {
        Equipment.Dumbbell or Equipment.Kettlebell => 0.4m,
        Equipment.Cable => 0.9m,
        _ => 1m,
    };

    /// <summary>The thresholds for an exercise, or null if it is not ranked.</summary>
    public static decimal[]? Thresholds(Exercise exercise, RankStandard standard)
    {
        if (Unranked.Contains(exercise.Id) || exercise.MuscleGroup == MuscleGroup.FullBody) return null;
        var bodyweight = IsBodyweight(exercise);
        decimal[] t = bodyweight ? Bodyweight
            : ByExercise.TryGetValue(exercise.Id, out var own) ? own
            : ByMuscle[exercise.MuscleGroup].Select(x => x * EquipmentFactor(exercise.Equipment)).ToArray();
        if (standard == RankStandard.Women)
            t = bodyweight ? t.Select(x => 1m + (x - 1m) * 0.6m).ToArray() : t.Select(x => x * 0.65m).ToArray();
        return t;
    }

    public static bool IsBodyweight(Exercise exercise) => exercise.Equipment == Equipment.Bodyweight;

    /// <summary>Position of a ratio on the scale defined by six tier thresholds.</summary>
    public static RankScore Score(decimal ratio, IReadOnlyList<decimal> t)
    {
        if (ratio <= 0) return new(0);
        if (ratio < t[0]) return new((double)(ratio / t[0]));
        for (var i = 0; i < t.Count - 1; i++)
            if (ratio < t[i + 1]) return new(1 + i + (double)((ratio - t[i]) / (t[i + 1] - t[i])));
        var top = (double)((ratio - t[^1]) / (t[^1] - t[^2]));
        return new(Math.Min(6.999, 6 + top));
    }

    public static RankReport? Compute(
        IReadOnlyDictionary<Guid, IReadOnlyList<ExerciseSession>> sessions, IEnumerable<Exercise> exercises,
        decimal? bodyWeightKg, DateOnly today, RankStandard standard)
    {
        if (bodyWeightKg is not { } bw || bw <= 0) return null;
        var from = today.AddDays(-LookbackDays);
        var best = new Dictionary<MuscleGroup, LiftRank>();

        foreach (var ex in exercises)
        {
            if (!sessions.TryGetValue(ex.Id, out var list) || Thresholds(ex, standard) is not { } t) continue;
            var bodyweight = IsBodyweight(ex);
            decimal top = 0;
            foreach (var s in list)
            {
                if (s.Date < from || s.Date > today) continue;
                foreach (var set in s.Sets)
                {
                    var load = bodyweight ? bw + set.WeightKg : set.WeightKg;
                    var e1 = OneRepMax.Epley(load, Math.Min(set.Reps, RepCap));
                    if (e1 > top) top = e1;
                }
            }
            if (top <= 0) continue;

            var ratio = top / bw;
            var score = Score(ratio, t);
            var next = score.Tier < RankTier.Elite ? Math.Round(t[(int)score.Tier] * bw, 1) : (decimal?)null;
            var lift = new LiftRank(ex.Id, Math.Round(top, 1), Math.Round(ratio, 2), score, next, bodyweight);
            if (!best.TryGetValue(ex.MuscleGroup, out var current) || lift.Score.Value > current.Score.Value)
                best[ex.MuscleGroup] = lift;
        }

        var muscles = RankedMuscles
            .Select(m => best.TryGetValue(m, out var l) ? new MuscleRank(m, l.Score, l) : new MuscleRank(m, new(0), null))
            .ToList();
        return new RankReport(new(muscles.Average(m => m.Score.Value)), muscles, bw);
    }

    /// <summary>Reps at body weight (no added load) that reach an e1RM, or null if more than the cap.</summary>
    public static int? RepsAtBodyweight(decimal targetE1RmKg, decimal bodyWeightKg)
    {
        if (bodyWeightKg <= 0) return null;
        if (targetE1RmKg <= bodyWeightKg) return 1;
        var reps = (int)Math.Ceiling(Math.Round((targetE1RmKg / bodyWeightKg - 1m) * 30m, 1)); // targets are rounded to 0.1 kg
        return reps <= RepCap ? Math.Max(2, reps) : null;
    }
}
