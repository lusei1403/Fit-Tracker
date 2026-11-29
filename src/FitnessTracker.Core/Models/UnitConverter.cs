namespace FitnessTracker.Core.Models;

public static class UnitConverter
{
    public const decimal KgPerLb = 0.45359237m;

    public static decimal ToKg(decimal value, WeightUnit unit) =>
        unit == WeightUnit.Kg ? value : Math.Round(value * KgPerLb, 4);

    public static decimal FromKg(decimal kg, WeightUnit unit) =>
        unit == WeightUnit.Kg ? kg : kg / KgPerLb;

    /// <summary>Display value rounded to 0.1 ; format with "0.#".</summary>
    public static decimal Display(decimal kg, WeightUnit unit) =>
        Math.Round(FromKg(kg, unit), 1, MidpointRounding.AwayFromZero);

    public static string Label(WeightUnit unit) => unit == WeightUnit.Kg ? "kg" : "lb";

    /// <summary>Default stepper increment for the weight input.</summary>
    public static decimal Increment(WeightUnit unit) => unit == WeightUnit.Kg ? 2.5m : 5m;
}
