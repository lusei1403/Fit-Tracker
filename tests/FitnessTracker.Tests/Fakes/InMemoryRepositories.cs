using System.Text.Json;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Storage;

namespace FitnessTracker.Tests.Fakes;

/// <summary>Stores JSON copies so tests catch code that relies on object identity with storage.</summary>
public class InMemoryStore<T>(Func<T, Guid> id)
{
    private readonly Dictionary<Guid, string> _items = new();

    private static T Clone(string json) => JsonSerializer.Deserialize<T>(json, JsonDefaults.Options)!;
    private static string Ser(T item) => JsonSerializer.Serialize(item, JsonDefaults.Options);

    public Task<IReadOnlyList<T>> GetAllAsync() => Task.FromResult<IReadOnlyList<T>>(_items.Values.Select(Clone).ToList());
    public Task<T?> GetAsync(Guid key) => Task.FromResult(_items.TryGetValue(key, out var j) ? Clone(j) : default);
    public Task SaveAsync(T item) { _items[id(item)] = Ser(item); return Task.CompletedTask; }
    public Task DeleteAsync(Guid key) { _items.Remove(key); return Task.CompletedTask; }
    public Task ReplaceAllAsync(IEnumerable<T> items)
    {
        _items.Clear();
        foreach (var i in items) _items[id(i)] = Ser(i);
        return Task.CompletedTask;
    }
    public int Count => _items.Count;
}

public class InMemoryExerciseRepository() : InMemoryStore<Exercise>(e => e.Id), IExerciseRepository;

public class InMemoryWorkoutRepository() : InMemoryStore<Workout>(w => w.Id), IWorkoutRepository;

public class InMemoryTemplateRepository() : InMemoryStore<WorkoutTemplate>(t => t.Id), ITemplateRepository;

public class InMemoryMeasurementRepository() : InMemoryStore<BodyMeasurement>(m => m.Id), IMeasurementRepository;

public class InMemoryGoalRepository() : InMemoryStore<Goal>(g => g.Id), IGoalRepository;

public class InMemorySettingsRepository : ISettingsRepository
{
    private string _json = JsonSerializer.Serialize(new AppSettings(), JsonDefaults.Options);
    public Task<AppSettings> GetAsync() => Task.FromResult(JsonSerializer.Deserialize<AppSettings>(_json, JsonDefaults.Options)!);
    public Task SaveAsync(AppSettings s) { _json = JsonSerializer.Serialize(s, JsonDefaults.Options); return Task.CompletedTask; }
}

public class FakeTime(DateTime localNow) : TimeProvider
{
    public DateTime Now { get; set; } = localNow;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
}

/// <summary>A fully wired set of services over in-memory storage.</summary>
public class TestApp
{
    public InMemoryExerciseRepository Exercises { get; } = new();
    public InMemoryWorkoutRepository Workouts { get; } = new();
    public InMemorySettingsRepository Settings { get; } = new();
    public InMemoryTemplateRepository Templates { get; } = new();
    public InMemoryMeasurementRepository Measurements { get; } = new();
    public InMemoryGoalRepository Goals { get; } = new();
    public FakeTime Time { get; } = new(new DateTime(2026, 11, 26, 18, 0, 0));

    public ExerciseService ExerciseService => new(Exercises, Workouts, Settings);
    public WorkoutService WorkoutService => new(Workouts, Exercises, Time);
    public TemplateService TemplateService => new(Templates, Workouts, Exercises, Settings, WorkoutService);
    public MeasurementService MeasurementService => new(Measurements);
    public GoalService GoalService => new(Goals, Workouts, Measurements, Exercises, Time);
    public BackupService BackupService => new(Exercises, Workouts, Settings, Templates, Goals, Measurements, Time);

    public async Task<TestApp> SeededAsync()
    {
        await ExerciseService.EnsureSeededAsync();
        return this;
    }
}
