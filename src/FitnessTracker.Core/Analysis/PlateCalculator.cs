using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="PerSide">Plates to load on each side, heaviest first (in the given unit).</param>
/// <param name="Remainder">Total weight that cannot be loaded with the available plates.</param>
/// <param name="BelowBar">The target is lighter than the empty bar.</param>
public sealed record PlateLoad(IReadOnlyList<decimal> PerSide, decimal Remainder, bool BelowBar);

public static class PlateCalculator
{
    public static readonly IReadOnlyList<decimal> KgPlates = [25m, 20m, 15m, 10m, 5m, 2.5m, 1.25m];
    public static readonly IReadOnlyList<decimal> LbPlates = [45m, 35m, 25m, 10m, 5m, 2.5m];

    /// <summary>Greedy per-side loading. All values are in <paramref name="unit"/>.</summary>
    public static PlateLoad Calculate(decimal totalWeight, decimal barWeight, WeightUnit unit)
    {
        if (totalWeight < barWeight || totalWeight <= 0) return new PlateLoad([], 0m, true);

        var plates = unit == WeightUnit.Kg ? KgPlates : LbPlates;
        var perSide = (totalWeight - barWeight) / 2m;
        var loaded = new List<decimal>();
        foreach (var plate in plates)
        {
            while (perSide >= plate)
            {
                loaded.Add(plate);
                perSide -= plate;
            }
        }
        return new PlateLoad(loaded, perSide * 2m, false);
    }
}
