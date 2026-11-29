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
        if (!s.ExercisesSeeded)
        {
            if ((await exercises.GetAllAsync()).Count == 0)
                foreach (var e in SeedData.Exercises)
                    await exercises.SaveAsync(Clone(e));
            s.ExercisesSeeded = true;
            s.SeedNamesLocalized = true;
            await settings.SaveAsync(s);
        }
        if (!s.SeedNamesLocalized)
        {
            await LocalizeLegacySeedNamesAsync();
            s.SeedNamesLocalized = true;
            await settings.SaveAsync(s);
        }
    }

    /// <summary>
    /// Renames exercises that still carry the old English seed name to the German one.
    /// Exercises the user renamed are left alone.
    /// </summary>
    private async Task LocalizeLegacySeedNamesAsync()
    {
        var german = SeedData.Exercises.ToDictionary(e => e.Id, e => e.Name);
        var all = await exercises.GetAllAsync();
        foreach (var e in all)
        {
            if (!SeedData.LegacyEnglishNames.TryGetValue(e.Id, out var english) || e.Name != english) continue;
            var name = german[e.Id];
            // Never create a duplicate name.
            if (all.Any(o => o.Id != e.Id && string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase))) continue;
            e.Name = name;
            await exercises.SaveAsync(e);
        }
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
        var e = await exercises.GetAsync(id) ?? throw new ValidationException("Übung nicht gefunden.");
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
            throw new ValidationException($"Diese Übung kommt in {used} Training(s) vor. Archiviere sie stattdessen, damit dein Verlauf erhalten bleibt.");
        await exercises.DeleteAsync(id);
    }

    private static Exercise Clone(Exercise e) => new()
    {
        Id = e.Id, Name = e.Name, MuscleGroup = e.MuscleGroup, Equipment = e.Equipment, IsArchived = e.IsArchived,
    };
}
