namespace FitnessTracker.Core.Analysis;

public sealed record RepMax(int Reps, decimal WeightKg);

public static class RepMaxTable
{
    /// <summary>Expected weight for each rep count from an estimated 1RM (inverse Epley).</summary>
    public static IReadOnlyList<RepMax> From(decimal oneRepMaxKg, IEnumerable<int> reps) =>
        reps.Select(r => new RepMax(r,
            oneRepMaxKg <= 0 || r <= 0 ? 0m
            : r == 1 ? oneRepMaxKg
            : oneRepMaxKg / (1m + r / 30m))).ToList();
}
