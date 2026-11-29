namespace FitnessTracker.Core.Models;

/// <summary>A training plan ("Push-Tag"): the exercises to do with target sets and reps.</summary>
public class WorkoutTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;

    /// <summary>Sort position in the plan list.</summary>
    public int Order { get; set; }

    public List<TemplateExercise> Exercises { get; set; } = new();
}

public class TemplateExercise
{
    public Guid ExerciseId { get; set; }
    public int Order { get; set; }
    public int Sets { get; set; } = 3;
    public int TargetReps { get; set; } = 8;

    /// <summary>Overrides the exercise's / the default rest time for this plan.</summary>
    public int? RestSeconds { get; set; }
}
