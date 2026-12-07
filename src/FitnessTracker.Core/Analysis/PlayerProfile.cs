using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Ranks">Null until a body weight has been recorded.</param>
public sealed record PlayerProfile(LevelInfo Level, RankReport? Ranks, IReadOnlyList<Challenge> Challenges, decimal? BodyWeightKg)
{
    /// <summary>Level, ranks and this week's challenges, sharing one session index and record list.</summary>
    public static PlayerProfile Build(
        IReadOnlyList<Workout> workouts, IReadOnlyList<Exercise> exercises, IEnumerable<BodyMeasurement> measurements,
        AppSettings settings, DateOnly today,
        IReadOnlyDictionary<Guid, IReadOnlyList<ExerciseSession>>? index = null, IReadOnlyList<PersonalRecordEvent>? events = null)
    {
        index ??= Sessions.ByExercise(workouts);
        events ??= PersonalRecordAnalyzer.GetRecordEvents(index);
        var byId = exercises.ToDictionary(e => e.Id);
        var bodyWeight = LatestBodyWeight(measurements);
        return new PlayerProfile(
            Experience.LevelFor(Experience.Total(workouts, byId, events, settings)),
            StrengthRanks.Compute(index, exercises, bodyWeight, today, settings.RankStandard),
            WeeklyChallenges.For(today, workouts, byId, events, settings),
            bodyWeight);
    }

    public static decimal? LatestBodyWeight(IEnumerable<BodyMeasurement> measurements) =>
        measurements.Where(m => m.WeightKg is > 0).MaxBy(m => m.Date)?.WeightKg;
}
