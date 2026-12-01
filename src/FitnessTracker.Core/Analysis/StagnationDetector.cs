using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public sealed record StagnationResult(
    bool IsStagnant,
    int SessionCount,
    decimal? BestBeforeWindowKg,
    decimal? BestInWindowKg)
{
    public static StagnationResult NotEnoughData(int sessions) => new(false, sessions, null, null);
}

public static class StagnationDetector
{
    public const int DefaultWindow = 4;

    /// <summary>
    /// An exercise is stagnant when the best estimated 1RM of its last <paramref name="window"/>
    /// sessions does not exceed the best estimated 1RM of all earlier sessions.
    /// Requires at least <paramref name="window"/> + 1 sessions with a load (bodyweight-only
    /// exercises logged at 0 kg are never flagged).
    /// </summary>
    public static StagnationResult Analyze(IEnumerable<Workout> workouts, Guid exerciseId, int window = DefaultWindow) =>
        Analyze(Sessions.ForExercise(workouts, exerciseId), window);

    public static StagnationResult Analyze(IReadOnlyList<ExerciseSession> sessions, int window = DefaultWindow)
    {
        if (window < 1) throw new ArgumentOutOfRangeException(nameof(window));
        var values = sessions
            .Select(s => s.BestEstimatedOneRepMax)
            .Where(v => v > 0)
            .ToList();
        if (values.Count < window + 1) return StagnationResult.NotEnoughData(values.Count);

        var before = values.Take(values.Count - window).Max();
        var inWindow = values.Skip(values.Count - window).Max();
        return new StagnationResult(inWindow <= before, values.Count, Math.Round(before, 2), Math.Round(inWindow, 2));
    }

    /// <summary>Ids of all exercises currently flagged as stagnant.</summary>
    public static IReadOnlyList<Guid> StagnantExercises(IEnumerable<Workout> workouts, int window = DefaultWindow) =>
        StagnantExercises(Sessions.ByExercise(workouts), window);

    /// <inheritdoc cref="StagnantExercises(IEnumerable{Workout}, int)"/>
    public static IReadOnlyList<Guid> StagnantExercises(IReadOnlyDictionary<Guid, IReadOnlyList<ExerciseSession>> sessions, int window = DefaultWindow)
    {
        return sessions
            .Where(kv => Analyze(kv.Value, window).IsStagnant)
            .Select(kv => kv.Key)
            .ToList();
    }
}
