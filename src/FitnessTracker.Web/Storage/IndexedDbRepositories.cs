using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using Microsoft.JSInterop;

namespace FitnessTracker.Web.Storage;

public sealed class IndexedDbExerciseRepository(IJSRuntime js) : IExerciseRepository
{
    private readonly IndexedDbStore<Exercise> _store = new(js, "exercises", e => e.Id);

    public Task<IReadOnlyList<Exercise>> GetAllAsync() => _store.GetAllAsync();
    public Task<Exercise?> GetAsync(Guid id) => _store.GetAsync(id);
    public Task SaveAsync(Exercise exercise) => _store.SaveAsync(exercise);
    public Task DeleteAsync(Guid id) => _store.DeleteAsync(id);
    public Task ReplaceAllAsync(IEnumerable<Exercise> exercises) => _store.ReplaceAllAsync(exercises);
}

public sealed class IndexedDbWorkoutRepository(IJSRuntime js) : IWorkoutRepository
{
    private readonly IndexedDbStore<Workout> _store = new(js, "workouts", w => w.Id);

    public Task<IReadOnlyList<Workout>> GetAllAsync() => _store.GetAllAsync();
    public Task<Workout?> GetAsync(Guid id) => _store.GetAsync(id);
    public Task SaveAsync(Workout workout) => _store.SaveAsync(workout);
    public Task DeleteAsync(Guid id) => _store.DeleteAsync(id);
    public Task ReplaceAllAsync(IEnumerable<Workout> workouts) => _store.ReplaceAllAsync(workouts);
}

public sealed class IndexedDbSettingsRepository(IJSRuntime js) : ISettingsRepository
{
    // Single record under a fixed key.
    private static readonly Guid Key = Guid.Parse("00000000-0000-0000-0000-00000000a001");
    private readonly IndexedDbStore<AppSettings> _store = new(js, "settings", _ => Key);

    public async Task<AppSettings> GetAsync() => await _store.GetAsync(Key) ?? new AppSettings();
    public Task SaveAsync(AppSettings settings) => _store.SaveAsync(settings);
}
