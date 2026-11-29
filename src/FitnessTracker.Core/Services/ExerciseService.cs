using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Core.Services;

public class ExerciseService(IExerciseRepository exercises, IWorkoutRepository workouts, ISettingsRepository settings)
{
    /// <summary>Seeds the default library once. Does nothing if already seeded or if data exists (e.g. after import).</summary>
    public async Task EnsureSeededAsync()
    {
        var s = await settings.GetAsync();
        if (s.ExercisesSeeded) return;
        if ((await exercises.GetAllAsync()).Count == 0)
            foreach (var e in SeedData.Exercises)
                await exercises.SaveAsync(Clone(e));
        s.ExercisesSeeded = true;
        await settings.SaveAsync(s);
    }

    public async Task<IReadOnlyList<Exercise>> GetAllAsync(bool includeArchived = false) =>
        (await exercises.GetAllAsync())
            .Where(e => includeArchived || !e.IsArchived)
            .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public Task<Exercise?> GetAsync(Guid id) => exercises.GetAsync(id);

    public async Task SaveAsync(Exercise exercise)
    {
        exercise.Name = exercise.Name?.Trim() ?? string.Empty;
        var errors = ExerciseValidator.Validate(exercise, await exercises.GetAllAsync());
        if (errors.Count > 0) throw new ValidationException(errors);
        await exercises.SaveAsync(exercise);
    }

    public async Task SetArchivedAsync(Guid id, bool archived)
    {
        var e = await exercises.GetAsync(id) ?? throw new ValidationException("Exercise not found.");
        e.IsArchived = archived;
        await exercises.SaveAsync(e);
    }

    public async Task<int> UsageCountAsync(Guid id) =>
        (await workouts.GetAllAsync()).Count(w => w.Exercises.Any(e => e.ExerciseId == id));

    /// <summary>Deletes an exercise that has never been used. Used exercises must be archived instead.</summary>
    public async Task DeleteAsync(Guid id)
    {
        var used = await UsageCountAsync(id);
        if (used > 0)
            throw new ValidationException($"This exercise is used in {used} workout(s). Archive it instead to keep your history.");
        await exercises.DeleteAsync(id);
    }

    private static Exercise Clone(Exercise e) => new()
    {
        Id = e.Id, Name = e.Name, MuscleGroup = e.MuscleGroup, Equipment = e.Equipment, IsArchived = e.IsArchived,
    };
}
