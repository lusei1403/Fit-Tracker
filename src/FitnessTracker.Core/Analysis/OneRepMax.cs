namespace FitnessTracker.Core.Analysis;

public static class OneRepMax
{
    /// <summary>
    /// Epley estimate: weight × (1 + reps / 30). A single rep is the weight itself.
    /// Returns 0 for zero or negative input (e.g. bodyweight sets logged as 0 kg).
    /// </summary>
    public static decimal Epley(decimal weightKg, int reps)
    {
        if (weightKg <= 0 || reps <= 0) return 0m;
        if (reps == 1) return weightKg;
        return weightKg * (1m + reps / 30m);
    }
}
