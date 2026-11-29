namespace FitnessTracker.Core.Models;

/// <summary>Body weight and circumferences on a day. Every value is optional.</summary>
public class BodyMeasurement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateOnly Date { get; set; }
    public decimal? WeightKg { get; set; }
    public decimal? BodyFatPercent { get; set; }
    public decimal? WaistCm { get; set; }
    public decimal? ChestCm { get; set; }
    public decimal? ArmCm { get; set; }
    public decimal? ThighCm { get; set; }
    public decimal? HipCm { get; set; }
}
