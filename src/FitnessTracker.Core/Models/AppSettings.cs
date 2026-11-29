namespace FitnessTracker.Core.Models;

public class AppSettings
{
    public WeightUnit Unit { get; set; } = WeightUnit.Kg;
    public ThemePreference Theme { get; set; } = ThemePreference.System;

    /// <summary>True once the default exercise library has been seeded, so deleting it does not re-seed.</summary>
    public bool ExercisesSeeded { get; set; }

    /// <summary>True once seeded English exercise names were renamed to German (runs once).</summary>
    public bool SeedNamesLocalized { get; set; }

    /// <summary>When the user last exported a backup (local time), used for backup reminders.</summary>
    public DateTime? LastBackupAt { get; set; }

    public PlanMode PlanMode { get; set; } = PlanMode.Flexible;

    public int DefaultRestSeconds { get; set; } = 120;

    public decimal BarWeightKg { get; set; } = 20m;

    /// <summary>Plan ids in rotation order (used when <see cref="PlanMode"/> is Rotation).</summary>
    public List<Guid> RotationOrder { get; set; } = new();
}
