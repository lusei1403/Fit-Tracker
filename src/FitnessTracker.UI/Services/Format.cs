using System.Globalization;
using FitnessTracker.Core.Models;

namespace FitnessTracker.UI.Services;

public static class Format
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Weight number in the display unit, e.g. "82.5".</summary>
    public static string Number(decimal kg, WeightUnit unit) => UnitConverter.Display(kg, unit).ToString("0.#", Inv);

    /// <summary>Weight with unit, e.g. "82.5 kg".</summary>
    public static string Weight(decimal kg, WeightUnit unit) => $"{Number(kg, unit)} {UnitConverter.Label(unit)}";

    /// <summary>A set, e.g. "82.5 × 5" or "BW × 10" for bodyweight.</summary>
    public static string Set(decimal kg, int reps, WeightUnit unit) =>
        kg == 0 ? $"BW × {reps}" : $"{Number(kg, unit)} × {reps}";

    /// <summary>Large volume, compact: 12 345 kg → "12.3k".</summary>
    public static string Volume(decimal kg, WeightUnit unit)
    {
        var v = UnitConverter.FromKg(kg, unit);
        return v >= 10_000 ? (v / 1000).ToString("0.#", Inv) + "k" : v.ToString("#,0", Inv);
    }

    /// <summary>"Sun 29 Nov", or "Sun 29 Nov 2025" outside the current year.</summary>
    public static string Date(DateTime d) =>
        d.ToString(d.Year == DateTime.Now.Year ? "ddd d MMM" : "ddd d MMM yyyy", Inv);
    public static string ShortDate(DateOnly d) => d.ToString("d MMM", Inv);
    public static string Time(DateTime d) => d.ToString("HH:mm", Inv);

    public static string Duration(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes:00}m" : $"{Math.Max(0, (int)t.TotalMinutes)} min";

    public static string Rpe(decimal? rpe) => rpe is { } r ? "@" + r.ToString("0.#", Inv) : string.Empty;

    public static string Enum<T>(T value) where T : struct, System.Enum => value switch
    {
        MuscleGroup.FullBody => "Full body",
        _ => value.ToString(),
    };

    public static string RecordLabel(Core.Analysis.RecordType t) => t switch
    {
        Core.Analysis.RecordType.HeaviestWeight => "Heaviest weight",
        Core.Analysis.RecordType.BestEstimatedOneRepMax => "Best est. 1RM",
        Core.Analysis.RecordType.MostReps => "Most reps",
        _ => t.ToString(),
    };
}
