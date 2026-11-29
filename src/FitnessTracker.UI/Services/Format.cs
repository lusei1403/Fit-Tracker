using System.Globalization;
using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Localization;
using FitnessTracker.Core.Models;

namespace FitnessTracker.UI.Services;

/// <summary>German display formatting (de-DE: decimal comma, German dates).</summary>
public static class Format
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Weight number in the display unit, e.g. "82,5".</summary>
    public static string Number(decimal kg, WeightUnit unit) => UnitConverter.Display(kg, unit).ToString("0.#", De);

    /// <summary>Weight with unit, e.g. "82,5 kg".</summary>
    public static string Weight(decimal kg, WeightUnit unit) => $"{Number(kg, unit)} {UnitConverter.Label(unit)}";

    /// <summary>A set, e.g. "82,5 × 5" or "KG × 10" for bodyweight.</summary>
    public static string Set(decimal kg, int reps, WeightUnit unit) =>
        kg == 0 ? $"KG × {reps}" : $"{Number(kg, unit)} × {reps}";

    /// <summary>Large volume, compact: 12 345 kg → "12,3 t" style number "12,3k".</summary>
    public static string Volume(decimal kg, WeightUnit unit)
    {
        var v = UnitConverter.FromKg(kg, unit);
        return v >= 10_000 ? (v / 1000).ToString("0.#", De) + "k" : v.ToString("#,0", De);
    }

    public static string Decimal(decimal value, string format = "0.#") => value.ToString(format, De);

    /// <summary>"So., 29. Nov.", or with year outside the current year.</summary>
    public static string Date(DateTime d) =>
        d.ToString(d.Year == DateTime.Now.Year ? "ddd, d. MMM" : "ddd, d. MMM yyyy", De);

    public static string LongDate(DateTime d) => d.ToString("dddd, d. MMMM", De);
    public static string ShortDate(DateOnly d) => d.ToString("d. MMM", De);
    public static string MonthYear(int year, int month) => new DateTime(year, month, 1).ToString("MMMM yyyy", De);
    public static string Time(DateTime d) => d.ToString("HH:mm", De);

    public static string Duration(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes:00} min" : $"{Math.Max(0, (int)t.TotalMinutes)} min";

    /// <summary>Timer style "1:24".</summary>
    public static string Clock(TimeSpan t) => $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    public static string Rpe(decimal? rpe) => rpe is { } r ? "@" + r.ToString("0.#", De) : string.Empty;

    public static string Enum(MuscleGroup m) => GermanLabels.Of(m);
    public static string Enum(Equipment e) => GermanLabels.Of(e);
    public static string Enum(BodyRegion r) => GermanLabels.Of(r);
    public static string Enum(GoalType g) => GermanLabels.Of(g);

    public static string RecordLabel(RecordType t) => GermanLabels.Of(t);

    public static string Plural(int n, string one, string many) => n == 1 ? $"{n} {one}" : $"{n} {many}";
}
