using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Core.Services;

public class TemplateService(
    ITemplateRepository templates,
    IWorkoutRepository workouts,
    IExerciseRepository exercises,
    ISettingsRepository settings,
    WorkoutService workoutService)
{
    public async Task<IReadOnlyList<WorkoutTemplate>> GetAllAsync() =>
        (await templates.GetAllAsync())
            .OrderBy(t => t.Order)
            .ThenBy(t => t.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public Task<WorkoutTemplate?> GetAsync(Guid id) => templates.GetAsync(id);

    public async Task SaveAsync(WorkoutTemplate template)
    {
        template.Name = template.Name?.Trim() ?? string.Empty;
        var known = (await exercises.GetAllAsync()).Select(e => e.Id).ToHashSet();
        var errors = TemplateValidator.Validate(template, await templates.GetAllAsync(), known);
        if (errors.Count > 0) throw new ValidationException(errors);
        var i = 0;
        foreach (var e in template.Exercises.OrderBy(e => e.Order).ToList()) e.Order = i++;
        await templates.SaveAsync(template);
    }

    /// <summary>Deletes a plan and removes it from the rotation. Workouts started from it are kept.</summary>
    public async Task DeleteAsync(Guid id)
    {
        await templates.DeleteAsync(id);
        var s = await settings.GetAsync();
        if (s.RotationOrder.Remove(id)) await settings.SaveAsync(s);
    }

    /// <summary>
    /// The plan after the one used most recently in the rotation (wrapping around), or the first
    /// one if no rotation plan was used yet. Unknown or deleted ids are ignored. Null if the
    /// rotation is empty.
    /// </summary>
    public async Task<WorkoutTemplate?> GetNextInRotationAsync()
    {
        var s = await settings.GetAsync();
        var all = (await templates.GetAllAsync()).ToDictionary(t => t.Id);
        var rotation = s.RotationOrder.Where(all.ContainsKey).ToList();
        if (rotation.Count == 0) return null;

        var lastUsed = (await workouts.GetAllAsync())
            .Where(w => w.IsCompleted && w.TemplateId is { } t && rotation.Contains(t))
            .MaxBy(w => w.StartedAt);
        if (lastUsed is null) return all[rotation[0]];

        var index = rotation.IndexOf(lastUsed.TemplateId!.Value);
        return all[rotation[(index + 1) % rotation.Count]];
    }

    /// <summary>
    /// Saves a workout as a new plan: its exercises in order, the number of working sets and the
    /// reps of the first working set as target (warm-ups are not copied).
    /// </summary>
    public async Task<WorkoutTemplate> CreateFromWorkoutAsync(Guid workoutId, string name)
    {
        var workout = await workouts.GetAsync(workoutId) ?? throw new ValidationException("Training nicht gefunden.");
        var plan = new WorkoutTemplate { Name = name, Order = (await templates.GetAllAsync()).Count };
        foreach (var group in workout.Exercises.OrderBy(e => e.Order).GroupBy(e => e.ExerciseId))
        {
            var sets = group.SelectMany(e => e.OrderedSets).ToList();
            var working = sets.Where(s => s.Type == SetType.Working).ToList();
            plan.Exercises.Add(new TemplateExercise
            {
                ExerciseId = group.Key,
                Order = plan.Exercises.Count,
                Sets = Math.Clamp(working.Count, 1, TemplateValidator.MaxSets),
                TargetReps = Math.Clamp((working.FirstOrDefault() ?? sets.FirstOrDefault())?.Reps ?? 8, 1, TemplateValidator.MaxTargetReps),
            });
        }
        await SaveAsync(plan);
        return plan;
    }

    /// <summary>
    /// Starts a workout from a plan: each exercise with its target number of sets, pre-filled
    /// from history. Returns the active workout unchanged if one is already in progress.
    /// </summary>
    public async Task<Workout> StartAsync(Guid templateId)
    {
        var template = await templates.GetAsync(templateId) ?? throw new ValidationException("Plan nicht gefunden.");
        var active = await workoutService.GetActiveAsync();
        if (active is not null) return active;

        var workout = await workoutService.StartAsync();
        workout.TemplateId = template.Id;
        await workoutService.SaveAsync(workout);

        var known = (await exercises.GetAllAsync()).Select(e => e.Id).ToHashSet();
        foreach (var te in template.Exercises.OrderBy(e => e.Order).Where(e => known.Contains(e.ExerciseId)))
        {
            var we = await workoutService.AddExerciseAsync(workout, te.ExerciseId);
            while (we.Sets.Count < te.Sets) await workoutService.AddSetAsync(workout, we);
        }
        return workout;
    }
}
