namespace FitnessTracker.Core.Models;

/// <summary>A training session. Aggregate root: owns its exercises and their sets.</summary>
public class Workout
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Local date and time the workout started. Its date part is the workout date.</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>Null while the workout is in progress.</summary>
    public DateTime? CompletedAt { get; set; }

    public string? Notes { get; set; }

    public List<WorkoutExercise> Exercises { get; set; } = new();

    public bool IsCompleted => CompletedAt is not null;

    public DateOnly Date => DateOnly.FromDateTime(StartedAt);

    public IEnumerable<SetEntry> AllSets => Exercises.SelectMany(e => e.Sets);
}

/// <summary>One exercise performed within a workout (references <see cref="Exercise"/> by id).</summary>
public class WorkoutExercise
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExerciseId { get; set; }
    public int Order { get; set; }
    public string? Notes { get; set; }
    public List<SetEntry> Sets { get; set; } = new();

    public IEnumerable<SetEntry> OrderedSets => Sets.OrderBy(s => s.Order);
}

/// <summary>A single set. Weight is always stored in kilograms.</summary>
public class SetEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Order { get; set; }
    public decimal WeightKg { get; set; }
    public int Reps { get; set; }

    /// <summary>Optional rate of perceived exertion, 1–10 in 0.5 steps.</summary>
    public decimal? Rpe { get; set; }

    public decimal Volume => WeightKg * Reps;
}
