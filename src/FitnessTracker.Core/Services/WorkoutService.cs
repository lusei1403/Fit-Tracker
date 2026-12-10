using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Core.Services;

/// <summary>
/// Workout logging flow. Every mutating call persists immediately, so an in-progress workout
/// survives a reload or the browser being killed mid-set.
/// </summary>
public class WorkoutService(IWorkoutRepository workouts, IExerciseRepository exercises, TimeProvider time)
{
    private DateTime Now => time.GetLocalNow().DateTime;

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public Task<IReadOnlyList<Workout>> GetAllAsync() => workouts.GetAllAsync();

    public Task<Workout?> GetAsync(Guid id) => workouts.GetAsync(id);

    /// <summary>Completed workouts, newest first.</summary>
    public async Task<IReadOnlyList<Workout>> GetHistoryAsync() =>
        (await workouts.GetAllAsync()).Where(w => w.IsCompleted).OrderByDescending(w => w.StartedAt).ToList();

    /// <summary>The most recently started workout that has not been finished.</summary>
    public async Task<Workout?> GetActiveAsync() =>
        (await workouts.GetAllAsync()).Where(w => !w.IsCompleted).MaxBy(w => w.StartedAt);

    /// <summary>Starts a new workout, or returns the one already in progress.</summary>
    public async Task<Workout> StartAsync()
    {
        var active = await GetActiveAsync();
        if (active is not null) return active;
        var workout = new Workout { StartedAt = Now };
        await workouts.SaveAsync(workout);
        return workout;
    }

    /// <summary>Adds an exercise with one set pre-filled from the last session.</summary>
    public async Task<WorkoutExercise> AddExerciseAsync(Workout workout, Guid exerciseId)
    {
        _ = await exercises.GetAsync(exerciseId) ?? throw new ValidationException("Übung nicht gefunden.");
        var we = new WorkoutExercise
        {
            ExerciseId = exerciseId,
            Order = workout.Exercises.Count == 0 ? 0 : workout.Exercises.Max(e => e.Order) + 1,
        };
        workout.Exercises.Add(we);
        await AddSetCoreAsync(workout, we);
        await workouts.SaveAsync(workout);
        return we;
    }

    /// <summary>Appends a set pre-filled from history (or a copy of the previous set).</summary>
    public async Task<SetEntry> AddSetAsync(Workout workout, WorkoutExercise we)
    {
        var set = await AddSetCoreAsync(workout, we);
        await workouts.SaveAsync(workout);
        return set;
    }

    /// <summary>One-tap duplicate of the last set of this exercise.</summary>
    public async Task<SetEntry> CopyLastSetAsync(Workout workout, WorkoutExercise we)
    {
        var last = we.OrderedSets.LastOrDefault();
        if (last is null) return await AddSetAsync(workout, we);
        var set = new SetEntry { Order = NextOrder(we), WeightKg = last.WeightKg, Reps = last.Reps, Rpe = last.Rpe, Type = last.Type, IsCompleted = workout.IsCompleted };
        we.Sets.Add(set);
        await workouts.SaveAsync(workout);
        return set;
    }

    public async Task UpdateSetAsync(Workout workout, SetEntry set, decimal weightKg, int reps, decimal? rpe)
    {
        var errors = SetValidator.Validate(weightKg, reps, rpe);
        if (errors.Count > 0) throw new ValidationException(errors);
        set.WeightKg = weightKg;
        set.Reps = reps;
        set.Rpe = rpe;
        await workouts.SaveAsync(workout);
    }

    public async Task RemoveSetAsync(Workout workout, WorkoutExercise we, SetEntry set)
    {
        we.Sets.Remove(set);
        Renumber(we.Sets.OrderBy(s => s.Order), (s, i) => s.Order = i);
        await workouts.SaveAsync(workout);
    }

    public async Task RemoveExerciseAsync(Workout workout, WorkoutExercise we)
    {
        workout.Exercises.Remove(we);
        Renumber(workout.Exercises.OrderBy(e => e.Order), (e, i) => e.Order = i);
        await workouts.SaveAsync(workout);
    }

    /// <summary>Moves an exercise up (-1) or down (+1).</summary>
    public async Task MoveExerciseAsync(Workout workout, WorkoutExercise we, int delta)
    {
        var ordered = workout.Exercises.OrderBy(e => e.Order).ToList();
        var from = ordered.IndexOf(we);
        var to = Math.Clamp(from + delta, 0, ordered.Count - 1);
        if (from < 0 || from == to) return;
        ordered.RemoveAt(from);
        ordered.Insert(to, we);
        Renumber(ordered, (e, i) => e.Order = i);
        await workouts.SaveAsync(workout);
    }

    /// <summary>Checks a set off (or on again). Checking one off ends a pause: you are training again.</summary>
    public async Task SetCompletedAsync(Workout workout, SetEntry set, bool completed)
    {
        set.IsCompleted = completed;
        if (completed) EndPause(workout, Now);
        await workouts.SaveAsync(workout);
    }

    /// <summary>Cycles a set's type: Working → Warm-up → Drop → Working.</summary>
    public async Task CycleSetTypeAsync(Workout workout, SetEntry set)
    {
        set.Type = set.Type switch
        {
            SetType.Working => SetType.Warmup,
            SetType.Warmup => SetType.Drop,
            _ => SetType.Working,
        };
        await workouts.SaveAsync(workout);
    }

    public static int CountUncompleted(Workout workout) => workout.AllSets.Count(s => !s.IsCompleted);

    /// <summary>
    /// Completes the workout. Unchecked sets are dropped, unless <paramref name="keepUncompleted"/>
    /// marks them as done instead. Exercises left without sets are dropped.
    /// </summary>
    public async Task FinishAsync(Workout workout, bool keepUncompleted = false)
    {
        if (!workout.AllSets.Any(s => keepUncompleted || s.IsCompleted))
            throw new ValidationException("Hake mindestens einen Satz ab oder verwirf das Training.");

        foreach (var we in workout.Exercises)
        {
            if (keepUncompleted) we.Sets.ForEach(s => s.IsCompleted = true);
            else we.Sets.RemoveAll(s => !s.IsCompleted);
            Renumber(we.Sets.OrderBy(s => s.Order), (s, i) => s.Order = i);
        }
        workout.Exercises.RemoveAll(e => e.Sets.Count == 0);
        Renumber(workout.Exercises.OrderBy(e => e.Order), (e, i) => e.Order = i);
        var now = Now;
        EndPause(workout, now);
        workout.CompletedAt = now < workout.StartedAt ? workout.StartedAt : now;
        await SaveAsync(workout);
    }

    /// <summary>Pauses the running workout; the pause does not count as training time.</summary>
    public async Task PauseAsync(Workout workout)
    {
        if (workout.IsCompleted || workout.PausedAt is not null) return;
        workout.PausedAt = Now < workout.StartedAt ? workout.StartedAt : Now;
        await workouts.SaveAsync(workout);
    }

    public async Task ResumeAsync(Workout workout)
    {
        if (workout.PausedAt is null) return;
        EndPause(workout, Now);
        await workouts.SaveAsync(workout);
    }

    private static void EndPause(Workout workout, DateTime now)
    {
        if (workout.PausedAt is not { } p) return;
        workout.PausedSeconds += (int)Math.Max(0, (now - p).TotalSeconds);
        workout.PausedAt = null;
    }

    /// <summary>Validates and saves a workout (used when editing history).</summary>
    public async Task SaveAsync(Workout workout)
    {
        WorkoutValidator.EnsureValid(workout);
        await workouts.SaveAsync(workout);
    }

    public Task DeleteAsync(Guid id) => workouts.DeleteAsync(id);

    /// <summary>The most recent completed session of an exercise, excluding the given workout.</summary>
    public async Task<ExerciseSession?> GetLastSessionAsync(Guid exerciseId, Guid excludeWorkoutId) =>
        Sessions.ForExercise((await workouts.GetAllAsync()).Where(w => w.Id != excludeWorkoutId), exerciseId)
            .LastOrDefault();

    private async Task<SetEntry> AddSetCoreAsync(Workout workout, WorkoutExercise we)
    {
        var exercise = await exercises.GetAsync(we.ExerciseId);
        var s = SetSuggestions.Suggest(await workouts.GetAllAsync(), workout.Id, we, exercise?.Equipment ?? Equipment.Other);
        // In a finished workout (editing history) there is no check-off, so new sets count as done.
        var set = new SetEntry { Order = NextOrder(we), WeightKg = s.WeightKg, Reps = s.Reps, Rpe = s.Rpe, Type = s.Type, IsCompleted = workout.IsCompleted };
        we.Sets.Add(set);
        return set;
    }

    private static int NextOrder(WorkoutExercise we) => we.Sets.Count == 0 ? 0 : we.Sets.Max(s => s.Order) + 1;

    private static void Renumber<T>(IEnumerable<T> items, Action<T, int> set)
    {
        var i = 0;
        foreach (var item in items.ToList()) set(item, i++);
    }
}
