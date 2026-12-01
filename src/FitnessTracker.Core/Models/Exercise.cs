namespace FitnessTracker.Core.Models;

/// <summary>An exercise in the user's library (e.g. "Bench Press").</summary>
public class Exercise
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public MuscleGroup MuscleGroup { get; set; }
    public Equipment Equipment { get; set; }

    /// <summary>Archived exercises are hidden from pickers but kept so history stays intact.</summary>
    public bool IsArchived { get; set; }

    /// <summary>Rest between sets for this exercise; null uses the global default.</summary>
    public int? RestSeconds { get; set; }

    /// <summary>Personal note shown during training (e.g. "Sitzhöhe 4, enger Griff").</summary>
    public string? Notes { get; set; }
}
