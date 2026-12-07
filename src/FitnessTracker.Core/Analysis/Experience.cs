using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

public sealed record LevelInfo(int Level, long TotalXp, long XpIntoLevel, long XpForNextLevel)
{
    public double Progress => XpForNextLevel <= 0 ? 1 : (double)XpIntoLevel / XpForNextLevel;
}

/// <summary>A line of the XP breakdown for one workout.</summary>
public sealed record XpItem(string Label, long Xp);

public sealed record RankUp(MuscleGroup? Muscle, RankTier From, RankTier To);

/// <summary>What one finished workout earned.</summary>
public sealed record WorkoutReward(
    long Xp, IReadOnlyList<XpItem> Items, LevelInfo Before, LevelInfo After,
    IReadOnlyList<RankUp> RankUps, IReadOnlyList<Challenge> ChallengesCompleted)
{
    public bool LevelUp => After.Level > Before.Level;
}

/// <summary>Experience points and levels, derived from the history (nothing is stored).</summary>
public static class Experience
{
    public const int XpPerSet = 10, XpPerWorkout = 50, XpPerRecord = 25, XpPerChallenge = 100;

    /// <summary>Total XP needed to reach a level (level 1 needs 0; each level costs 50 more than the last).</summary>
    public static long XpToReach(int level) => level <= 1 ? 0 : 200L * (level - 1) + 25L * (level - 1) * (level - 2);

    public static LevelInfo LevelFor(long xp)
    {
        xp = Math.Max(0, xp);
        var level = 1;
        while (XpToReach(level + 1) <= xp) level++;
        var start = XpToReach(level);
        return new LevelInfo(level, xp, xp - start, XpToReach(level + 1) - start);
    }

    public static int StatSets(Workout w) => w.AllSets.Count(s => s.CountsForStats);

    /// <summary>XP for everything ever done: workouts, sets, records and finished weekly challenges.</summary>
    public static long Total(IReadOnlyList<Workout> workouts, IReadOnlyDictionary<Guid, Exercise> exercises,
        IReadOnlyList<PersonalRecordEvent> recordEvents, AppSettings settings)
    {
        var done = workouts.Where(w => w.IsCompleted).ToList();
        long xp = done.Sum(w => XpPerWorkout + (long)XpPerSet * StatSets(w)) + (long)XpPerRecord * recordEvents.Count;
        foreach (var week in done.Select(w => DateHelpers.StartOfWeek(w.Date)).Distinct())
            xp += XpPerChallenge * WeeklyChallenges.For(week, done, exercises, recordEvents, settings).Count(c => c.Done);
        return xp;
    }

    /// <summary>XP, level change, rank-ups and challenges that a finished workout brought.</summary>
    public static WorkoutReward ForWorkout(
        Workout workout, IReadOnlyList<Workout> workouts, IReadOnlyList<Exercise> exercises, decimal? bodyWeightKg, AppSettings settings)
    {
        var byId = exercises.ToDictionary(e => e.Id);
        var with = workouts.Where(w => w.IsCompleted).ToList();
        if (!with.Any(w => w.Id == workout.Id)) with.Add(workout);
        var without = with.Where(w => w.Id != workout.Id).ToList();

        var indexWith = Sessions.ByExercise(with);
        var indexWithout = Sessions.ByExercise(without);
        var eventsWith = PersonalRecordAnalyzer.GetRecordEvents(indexWith);
        var eventsWithout = PersonalRecordAnalyzer.GetRecordEvents(indexWithout);

        var challengesBefore = WeeklyChallenges.For(workout.Date, without, byId, eventsWithout, settings);
        var completed = WeeklyChallenges.For(workout.Date, with, byId, eventsWith, settings)
            .Where(c => c.Done && !challengesBefore.Single(b => b.Id == c.Id).Done).ToList();

        var records = eventsWith.Count(e => e.Set.WorkoutId == workout.Id);
        var items = new List<XpItem> { new("Training abgeschlossen", XpPerWorkout) };
        var sets = StatSets(workout);
        if (sets > 0) items.Add(new($"{sets} {(sets == 1 ? "Satz" : "Sätze")}", (long)XpPerSet * sets));
        if (records > 0) items.Add(new($"{records} {(records == 1 ? "Rekord" : "Rekorde")}", (long)XpPerRecord * records));
        items.AddRange(completed.Select(c => new XpItem($"Challenge: {c.Title}", XpPerChallenge)));
        var gained = items.Sum(i => i.Xp);

        var after = Total(with, byId, eventsWith, settings);
        var today = workout.Date;
        var ranksBefore = StrengthRanks.Compute(indexWithout, exercises, bodyWeightKg, today, settings.RankStandard);
        var ranksAfter = StrengthRanks.Compute(indexWith, exercises, bodyWeightKg, today, settings.RankStandard);
        var ups = new List<RankUp>();
        if (ranksBefore is not null && ranksAfter is not null)
        {
            if (ranksAfter.Overall.Tier > ranksBefore.Overall.Tier)
                ups.Add(new(null, ranksBefore.Overall.Tier, ranksAfter.Overall.Tier));
            foreach (var m in ranksAfter.Muscles)
            {
                var from = ranksBefore.Muscles.Single(b => b.Muscle == m.Muscle).Score.Tier;
                if (m.Score.Tier > from) ups.Add(new(m.Muscle, from, m.Score.Tier));
            }
        }

        return new WorkoutReward(gained, items, LevelFor(after - gained), LevelFor(after), ups, completed);
    }
}
