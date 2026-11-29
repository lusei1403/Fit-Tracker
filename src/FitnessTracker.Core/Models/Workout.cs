using System.Text.Json.Serialization;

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

    /// <summary>The plan this workout was started from, if any.</summary>
    public Guid? TemplateId { get; set; }

    public List<WorkoutExercise> Exercises { get; set; } = new();

    [JsonIgnore]
    public bool IsCompleted => CompletedAt is not null;

    [JsonIgnore]
    public DateOnly Date => DateOnly.FromDateTime(StartedAt);

    [JsonIgnore]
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

    [JsonIgnore]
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

    public SetType Type { get; set; } = SetType.Working;

    /// <summary>
    /// Whether the set was actually done. Defaults to true so data stored before this
    /// field existed counts as completed.
    /// </summary>
    public bool IsCompleted { get; set; } = true;

    /// <summary>Completed working or drop sets; warm-ups and unchecked sets never count for stats.</summary>
    [JsonIgnore]
    public bool CountsForStats => IsCompleted && Type != SetType.Warmup;

    [JsonIgnore]
    public decimal Volume => WeightKg * Reps;
}
