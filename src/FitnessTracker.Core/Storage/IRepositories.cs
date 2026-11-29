using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Storage;

/// <summary>
/// Persistence for exercises. Implemented per platform (IndexedDB in the browser,
/// SQLite in a future MAUI host). Implementations must store and return full object graphs.
/// </summary>
public interface IExerciseRepository
{
    Task<IReadOnlyList<Exercise>> GetAllAsync();
    Task<Exercise?> GetAsync(Guid id);
    Task SaveAsync(Exercise exercise);
    Task DeleteAsync(Guid id);

    /// <summary>Atomically replaces the whole store (used by backup import).</summary>
    Task ReplaceAllAsync(IEnumerable<Exercise> exercises);
}

/// <summary>Persistence for workouts. A workout is saved together with its exercises and sets.</summary>
public interface IWorkoutRepository
{
    Task<IReadOnlyList<Workout>> GetAllAsync();
    Task<Workout?> GetAsync(Guid id);
    Task SaveAsync(Workout workout);
    Task DeleteAsync(Guid id);

    /// <summary>Atomically replaces the whole store (used by backup import).</summary>
    Task ReplaceAllAsync(IEnumerable<Workout> workouts);
}

/// <summary>Persistence for workout plans.</summary>
public interface ITemplateRepository
{
    Task<IReadOnlyList<WorkoutTemplate>> GetAllAsync();
    Task<WorkoutTemplate?> GetAsync(Guid id);
    Task SaveAsync(WorkoutTemplate template);
    Task DeleteAsync(Guid id);
    Task ReplaceAllAsync(IEnumerable<WorkoutTemplate> templates);
}

public interface IMeasurementRepository
{
    Task<IReadOnlyList<BodyMeasurement>> GetAllAsync();
    Task<BodyMeasurement?> GetAsync(Guid id);
    Task SaveAsync(BodyMeasurement measurement);
    Task DeleteAsync(Guid id);
    Task ReplaceAllAsync(IEnumerable<BodyMeasurement> measurements);
}

public interface IGoalRepository
{
    Task<IReadOnlyList<Goal>> GetAllAsync();
    Task<Goal?> GetAsync(Guid id);
    Task SaveAsync(Goal goal);
    Task DeleteAsync(Guid id);
    Task ReplaceAllAsync(IEnumerable<Goal> goals);
}

public interface ISettingsRepository
{
    Task<AppSettings> GetAsync();
    Task SaveAsync(AppSettings settings);
}
