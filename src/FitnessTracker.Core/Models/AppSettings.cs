namespace FitnessTracker.Core.Models;

public class AppSettings
{
    public WeightUnit Unit { get; set; } = WeightUnit.Kg;
    public ThemePreference Theme { get; set; } = ThemePreference.System;

    /// <summary>True once the default exercise library has been seeded, so deleting it does not re-seed.</summary>
    public bool ExercisesSeeded { get; set; }
}
