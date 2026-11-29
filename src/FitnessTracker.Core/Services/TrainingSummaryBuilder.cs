using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Services;

// Compact, serialisable view of recent training. Intended as the payload for a future
// AI coach (e.g. sent to the Claude API), so the coach never needs the raw database.

public sealed record TrainingSummary(
    DateOnly GeneratedFor,
    int Weeks,
    int WorkoutsInPeriod,
    int WeeklyStreak,
    IReadOnlyList<ExerciseTrend> Exercises,
    IReadOnlyList<WeeklyVolumeSummary> WeeklyVolume);

public sealed record ExerciseTrend(
    string Name,
    string MuscleGroup,
    IReadOnlyList<SessionSummary> Sessions,
    decimal? BestEstimatedOneRepMaxKg,
    bool Stagnant);

public sealed record SessionSummary(DateOnly Date, string Sets, decimal TopEstimatedOneRepMaxKg, decimal? MaxRpe);

public sealed record WeeklyVolumeSummary(DateOnly WeekStart, IReadOnlyDictionary<string, decimal> VolumeKgByMuscleGroup);

public static class TrainingSummaryBuilder
{
    public static TrainingSummary Build(
        IReadOnlyCollection<Workout> workouts, IReadOnlyCollection<Exercise> exercises, DateOnly today, int weeks = 8)
    {
        var from = DateHelpers.StartOfWeek(today).AddDays(-7 * (weeks - 1));
        var recent = workouts.Where(w => w.IsCompleted && w.Date >= from && w.Date <= today).ToList();
        var names = exercises.ToDictionary(e => e.Id);

        var trends = recent.SelectMany(w => w.Exercises).Select(e => e.ExerciseId).Distinct()
            .Where(names.ContainsKey)
            .Select(id =>
            {
                var sessions = Sessions.ForExercise(recent, id);
                return new ExerciseTrend(
                    names[id].Name,
                    names[id].MuscleGroup.ToString(),
                    sessions.Select(s => new SessionSummary(
                        s.Date,
                        string.Join(", ", s.Sets.Select(x => $"{x.WeightKg:0.##}x{x.Reps}" + (x.Rpe is { } r ? $"@{r:0.#}" : ""))),
                        Math.Round(s.BestEstimatedOneRepMax, 1),
                        s.Sets.Max(x => x.Rpe))).ToList(),
                    PersonalRecordAnalyzer.GetRecords(workouts, id) is { } pr ? Math.Round(pr.BestEstimatedOneRepMax.EstimatedOneRepMaxKg, 1) : null,
                    StagnationDetector.Analyze(workouts, id).IsStagnant);
            })
            .OrderBy(t => t.Name)
            .ToList();

        var volume = VolumeAnalyzer.WeeklyVolumeByMuscleGroup(workouts, exercises, today, weeks)
            .Select(v => new WeeklyVolumeSummary(v.WeekStart, v.VolumeByMuscleGroup.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value)))
            .ToList();

        return new TrainingSummary(today, weeks, recent.Count, ConsistencyAnalyzer.WeeklyStreak(workouts, today), trends, volume);
    }
}
