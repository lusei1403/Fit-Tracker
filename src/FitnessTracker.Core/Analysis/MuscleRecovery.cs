using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public enum RecoveryStatus
{
    Recovered,
    Partial,
    Fatigued,
}

/// <param name="Percent">0–100; 100 = fully recovered.</param>
/// <param name="ReadyAt">When the muscle is back to ≥ 90 %, or null if it already is.</param>
public sealed record MuscleRecoveryState(MuscleGroup Muscle, int Percent, DateTime? ReadyAt, DateTime? LastTrained)
{
    public RecoveryStatus Status => MuscleRecovery.StatusOf(Percent);
}

/// <summary>
/// Simple, explainable recovery model (not medical advice):
/// each completed working set adds fatigue to its muscle (6 sets = fully fatigued, sets at RPE ≥ 9 count 1.25×,
/// full-body exercises count half for every muscle). Fatigue fades linearly over the recovery time:
/// 72 h for large muscles (chest, back, quads, hamstrings, glutes), 48 h for the rest.
/// Fatigue from several sessions adds up.
/// </summary>
public static class MuscleRecovery
{
    public const decimal SetsForFullFatigue = 6m;
    public const int ReadyPercent = 90;

    public static readonly IReadOnlyList<MuscleGroup> Muscles =
        Enum.GetValues<MuscleGroup>().Where(m => m != MuscleGroup.FullBody).ToList();

    public static TimeSpan RecoveryTime(MuscleGroup m) => m switch
    {
        MuscleGroup.Chest or MuscleGroup.Back or MuscleGroup.Quadriceps or MuscleGroup.Hamstrings or MuscleGroup.Glutes => TimeSpan.FromHours(72),
        _ => TimeSpan.FromHours(48),
    };

    public static RecoveryStatus StatusOf(int percent) =>
        percent >= ReadyPercent ? RecoveryStatus.Recovered : percent >= 50 ? RecoveryStatus.Partial : RecoveryStatus.Fatigued;

    public static IReadOnlyList<MuscleRecoveryState> Compute(IEnumerable<Workout> workouts, IEnumerable<Exercise> exercises, DateTime now)
    {
        var muscleOf = exercises.ToDictionary(e => e.Id, e => e.MuscleGroup);
        var loads = Muscles.ToDictionary(m => m, _ => new List<(DateTime End, decimal Load)>());

        foreach (var w in workouts.Where(w => w.IsCompleted))
        {
            var end = w.CompletedAt ?? w.StartedAt;
            if (end > now || now - end > TimeSpan.FromHours(72)) continue;
            var sets = new Dictionary<MuscleGroup, decimal>();
            foreach (var we in w.Exercises)
            {
                if (!muscleOf.TryGetValue(we.ExerciseId, out var muscle)) continue;
                var weighted = we.Sets.Where(s => s.CountsForStats).Sum(s => s.Rpe >= 9 ? 1.25m : 1m);
                if (weighted == 0) continue;
                if (muscle == MuscleGroup.FullBody)
                    foreach (var m in Muscles) sets[m] = sets.GetValueOrDefault(m) + weighted / 2m;
                else
                    sets[muscle] = sets.GetValueOrDefault(muscle) + weighted;
            }
            foreach (var (m, n) in sets) loads[m].Add((end, Math.Min(1m, n / SetsForFullFatigue)));
        }

        return Muscles.Select(m =>
        {
            var list = loads[m];
            var T = RecoveryTime(m);
            decimal FatigueAt(DateTime t) => list.Sum(x => x.Load * (decimal)Math.Max(0, 1 - (t - x.End).TotalHours / T.TotalHours));
            var fatigue = Math.Min(1m, FatigueAt(now));
            var percent = (int)Math.Round(100m * (1m - fatigue), MidpointRounding.AwayFromZero);
            DateTime? ready = null;
            if (percent < ReadyPercent)
            {
                for (var h = 1; h <= 24 * 7; h++)
                {
                    if (FatigueAt(now.AddHours(h)) <= 1m - ReadyPercent / 100m) { ready = now.AddHours(h); break; }
                }
            }
            DateTime? last = list.Count == 0 ? null : list.Max(x => x.End);
            return new MuscleRecoveryState(m, percent, ready, last);
        }).ToList();
    }
}
