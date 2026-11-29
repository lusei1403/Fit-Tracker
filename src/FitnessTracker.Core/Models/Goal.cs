namespace FitnessTracker.Core.Models;

public enum GoalType
{
    ExerciseOneRepMax,
    ExerciseHeaviest,
    BodyWeight,
    WorkoutsPerWeek,
}

public class Goal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public GoalType Type { get; set; }

    /// <summary>Required for the exercise goal types.</summary>
    public Guid? ExerciseId { get; set; }

    /// <summary>Target in kg (weights) or count (workouts per week).</summary>
    public decimal TargetValue { get; set; }

    /// <summary>The value when the goal was created; progress is measured from here.</summary>
    public decimal StartValue { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateOnly? Deadline { get; set; }
}
