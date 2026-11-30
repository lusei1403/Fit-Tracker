using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using Microsoft.JSInterop;

namespace FitnessTracker.Web.Storage;

public sealed class IndexedDbExerciseRepository(IJSRuntime js) : IExerciseRepository
{
    private readonly IndexedDbStore<Exercise> _store = new(js, "exercises", e => e.Id, ModelCloning.Clone);

    public Task<IReadOnlyList<Exercise>> GetAllAsync() => _store.GetAllAsync();
    public Task<Exercise?> GetAsync(Guid id) => _store.GetAsync(id);
    public Task SaveAsync(Exercise exercise) => _store.SaveAsync(exercise);
    public Task DeleteAsync(Guid id) => _store.DeleteAsync(id);
    public Task ReplaceAllAsync(IEnumerable<Exercise> exercises) => _store.ReplaceAllAsync(exercises);
}

public sealed class IndexedDbWorkoutRepository(IJSRuntime js) : IWorkoutRepository
{
    private readonly IndexedDbStore<Workout> _store = new(js, "workouts", w => w.Id, ModelCloning.Clone);

    public Task<IReadOnlyList<Workout>> GetAllAsync() => _store.GetAllAsync();
    public Task<Workout?> GetAsync(Guid id) => _store.GetAsync(id);
    public Task SaveAsync(Workout workout) => _store.SaveAsync(workout);
    public Task DeleteAsync(Guid id) => _store.DeleteAsync(id);
    public Task ReplaceAllAsync(IEnumerable<Workout> workouts) => _store.ReplaceAllAsync(workouts);
}

public sealed class IndexedDbTemplateRepository(IJSRuntime js) : ITemplateRepository
{
    private readonly IndexedDbStore<WorkoutTemplate> _store = new(js, "templates", t => t.Id, ModelCloning.Clone);

    public Task<IReadOnlyList<WorkoutTemplate>> GetAllAsync() => _store.GetAllAsync();
    public Task<WorkoutTemplate?> GetAsync(Guid id) => _store.GetAsync(id);
    public Task SaveAsync(WorkoutTemplate template) => _store.SaveAsync(template);
    public Task DeleteAsync(Guid id) => _store.DeleteAsync(id);
    public Task ReplaceAllAsync(IEnumerable<WorkoutTemplate> templates) => _store.ReplaceAllAsync(templates);
}

public sealed class IndexedDbGoalRepository(IJSRuntime js) : IGoalRepository
{
    private readonly IndexedDbStore<Goal> _store = new(js, "goals", g => g.Id, ModelCloning.Clone);

    public Task<IReadOnlyList<Goal>> GetAllAsync() => _store.GetAllAsync();
    public Task<Goal?> GetAsync(Guid id) => _store.GetAsync(id);
    public Task SaveAsync(Goal goal) => _store.SaveAsync(goal);
    public Task DeleteAsync(Guid id) => _store.DeleteAsync(id);
    public Task ReplaceAllAsync(IEnumerable<Goal> goals) => _store.ReplaceAllAsync(goals);
}

public sealed class IndexedDbMeasurementRepository(IJSRuntime js) : IMeasurementRepository
{
    private readonly IndexedDbStore<BodyMeasurement> _store = new(js, "measurements", m => m.Id, ModelCloning.Clone);

    public Task<IReadOnlyList<BodyMeasurement>> GetAllAsync() => _store.GetAllAsync();
    public Task<BodyMeasurement?> GetAsync(Guid id) => _store.GetAsync(id);
    public Task SaveAsync(BodyMeasurement measurement) => _store.SaveAsync(measurement);
    public Task DeleteAsync(Guid id) => _store.DeleteAsync(id);
    public Task ReplaceAllAsync(IEnumerable<BodyMeasurement> measurements) => _store.ReplaceAllAsync(measurements);
}

public sealed class IndexedDbSettingsRepository(IJSRuntime js) : ISettingsRepository
{
    // Single record under a fixed key.
    private static readonly Guid Key = Guid.Parse("00000000-0000-0000-0000-00000000a001");
    private readonly IndexedDbStore<AppSettings> _store = new(js, "settings", _ => Key, ModelCloning.Clone);

    public async Task<AppSettings> GetAsync() => await _store.GetAsync(Key) ?? new AppSettings();
    public Task SaveAsync(AppSettings settings) => _store.SaveAsync(settings);
}
