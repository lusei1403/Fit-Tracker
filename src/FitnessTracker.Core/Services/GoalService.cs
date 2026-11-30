using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Core.Services;

/// <param name="Forecast">Estimated date the goal is reached at the recent pace, if predictable.</param>
public sealed record GoalWithStatus(Goal Goal, GoalStatus Status, DateOnly? Forecast = null);

public class GoalService(
    IGoalRepository goals,
    IWorkoutRepository workouts,
    IMeasurementRepository measurements,
    IExerciseRepository exercises,
    TimeProvider time)
{
    private DateOnly Today => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    public async Task<IReadOnlyList<Goal>> GetAllAsync() =>
        (await goals.GetAllAsync()).OrderBy(g => g.CreatedAt).ToList();

    /// <summary>All goals with their progress, open goals closest to done first, reached goals last.</summary>
    public async Task<IReadOnlyList<GoalWithStatus>> GetWithStatusAsync()
    {
        var w = await workouts.GetAllAsync();
        var m = await measurements.GetAllAsync();
        return (await goals.GetAllAsync())
            .Select(g => new GoalWithStatus(g, GoalProgress.Evaluate(g, w, m, Today), GoalForecast.Estimate(g, w, m, Today)))
            .OrderBy(x => x.Status.Reached)
            .ThenByDescending(x => x.Status.Percent)
            .ToList();
    }

    /// <summary>Creates a goal whose start value is the current state.</summary>
    public async Task<Goal> CreateAsync(GoalType type, Guid? exerciseId, decimal target, DateOnly? deadline)
    {
        var goal = new Goal
        {
            Type = type,
            ExerciseId = exerciseId,
            TargetValue = target,
            Deadline = deadline,
            CreatedAt = time.GetLocalNow().DateTime,
        };
        await ValidateAsync(goal);
        goal.StartValue = GoalProgress.CurrentValue(goal, await workouts.GetAllAsync(), await measurements.GetAllAsync(), Today);
        await goals.SaveAsync(goal);
        return goal;
    }

    public async Task SaveAsync(Goal goal)
    {
        await ValidateAsync(goal);
        await goals.SaveAsync(goal);
    }

    public Task DeleteAsync(Guid id) => goals.DeleteAsync(id);

    private async Task ValidateAsync(Goal goal)
    {
        var known = (await exercises.GetAllAsync()).Select(e => e.Id).ToHashSet();
        var errors = GoalValidator.Validate(goal, known);
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}
