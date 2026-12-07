using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class StrengthRanksTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static readonly decimal[] BenchStd = [0.5m, 0.75m, 1.0m, 1.25m, 1.5m, 1.75m];

    [Theory]
    [InlineData(0.25, RankTier.Novice, 0.5)]
    [InlineData(0.5, RankTier.Bronze, 0.0)]
    [InlineData(0.875, RankTier.Silver, 0.5)]
    [InlineData(1.0, RankTier.Gold, 0.0)]
    [InlineData(1.75, RankTier.Elite, 0.0)]
    public void Score_interpolates_between_thresholds(double ratio, RankTier tier, double progress)
    {
        var s = StrengthRanks.Score((decimal)ratio, BenchStd);
        Assert.Equal(tier, s.Tier);
        Assert.Equal(progress, s.Progress, 3);
    }

    [Fact]
    public void Elite_is_capped_below_the_next_whole_number()
    {
        var s = StrengthRanks.Score(10m, BenchStd);
        Assert.Equal(RankTier.Elite, s.Tier);
        Assert.True(s.Value < 7);
    }

    [Fact]
    public void Muscle_rank_uses_ratio_to_body_weight_and_gives_next_target()
    {
        var w = new[] { Workout(Day(2026, 12, 1), Bench, (100, 1), (90, 3)) };
        var r = StrengthRanks.Compute(Sessions.ByExercise(w), All, 80m, Today, RankStandard.Men)!;

        var chest = r.Muscles.Single(m => m.Muscle == MuscleGroup.Chest);
        Assert.Equal(RankTier.Platinum, chest.Score.Tier);           // 100 / 80 = 1.25
        Assert.Equal(1.25m, chest.Best!.Ratio);
        Assert.Equal(120m, chest.Best.NextTierE1RmKg);                // Diamond starts at 1.5 × 80
        Assert.Equal(10, r.Muscles.Count);                            // full body is not ranked
        Assert.Equal(0.4, r.Overall.Value, 3);                        // one group at 4.0, nine untrained
    }

    [Fact]
    public void Bodyweight_exercises_count_body_weight_plus_added_load()
    {
        var w = new[] { Workout(Day(2026, 12, 1), PullUp, (0, 10)) };
        var r = StrengthRanks.Compute(Sessions.ByExercise(w), All, 80m, Today, RankStandard.Men)!;
        var back = r.Muscles.Single(m => m.Muscle == MuscleGroup.Back).Best!;
        Assert.True(back.BodyweightBased);
        Assert.Equal(106.7m, back.E1RmKg);                            // 80 × (1 + 10/30)
        Assert.Equal(RankTier.Platinum, back.Score.Tier);
        Assert.Equal(10, StrengthRanks.RepsAtBodyweight(106.7m, 80m));
    }

    [Fact]
    public void Women_standards_rank_the_same_lift_higher()
    {
        var w = new[] { Workout(Day(2026, 12, 1), Bench, (60, 1)) };
        var men = StrengthRanks.Compute(Sessions.ByExercise(w), All, 80m, Today, RankStandard.Men)!;
        var women = StrengthRanks.Compute(Sessions.ByExercise(w), All, 80m, Today, RankStandard.Women)!;
        Assert.True(women.Muscles[0].Score.Value > men.Muscles[0].Score.Value);
    }

    [Fact]
    public void Old_sessions_long_sets_and_missing_body_weight()
    {
        var w = new[]
        {
            Workout(Day(2025, 6, 1), Bench, (200, 1)),               // older than a year: ignored
            Workout(Day(2026, 12, 1), Bench, (60, 30)),              // counted as 15 reps
        };
        var r = StrengthRanks.Compute(Sessions.ByExercise(w), All, 80m, Today, RankStandard.Men)!;
        Assert.Equal(90m, r.Muscles.Single(m => m.Muscle == MuscleGroup.Chest).Best!.E1RmKg);
        Assert.Null(StrengthRanks.Compute(Sessions.ByExercise(w), All, null, Today, RankStandard.Men));
    }
}

public class ExperienceTests
{
    [Fact]
    public void Levels_cost_fifty_more_each_time()
    {
        Assert.Equal(0, Experience.XpToReach(1));
        Assert.Equal(200, Experience.XpToReach(2));
        Assert.Equal(450, Experience.XpToReach(3));
        var l = Experience.LevelFor(500);
        Assert.Equal((3, 50L, 300L), (l.Level, l.XpIntoLevel, l.XpForNextLevel));
        Assert.Equal(1, Experience.LevelFor(-5).Level);
    }

    [Fact]
    public void Total_counts_workouts_sets_records_and_challenges()
    {
        var settings = new AppSettings { WeeklyWorkoutTarget = 1 };
        var w = new[] { Workout(Day(2026, 12, 1), Bench, (100, 5), (100, 5), (100, 5)) };
        var byId = All.ToDictionary(e => e.Id);
        var events = PersonalRecordAnalyzer.GetRecordEvents(w);
        var challenges = WeeklyChallenges.For(new DateOnly(2026, 12, 1), w, byId, events, settings);
        Assert.Contains(challenges, c => c.Id == "workouts" && c.Done);
        Assert.Equal(50 + 30 + 100 * challenges.Count(c => c.Done), Experience.Total(w, byId, events, settings));
    }

    [Fact]
    public void Workout_reward_lists_xp_records_and_rank_ups()
    {
        var settings = new AppSettings { WeeklyWorkoutTarget = 3 };
        var first = Workout(Day(2026, 11, 2), Bench, (60, 1));
        var second = Workout(Day(2026, 11, 9), Bench, (100, 1), (80, 5));
        var reward = Experience.ForWorkout(second, [first, second], All, 80m, settings);

        Assert.Contains(reward.Items, i => i.Label == "Training abgeschlossen" && i.Xp == 50);
        Assert.Contains(reward.Items, i => i.Label == "2 Sätze" && i.Xp == 20);
        Assert.Contains(reward.Items, i => i.Label == "3 Rekorde" && i.Xp == 75); // heaviest, e1RM, most reps
        Assert.Equal(reward.Items.Sum(i => i.Xp), reward.Xp);
        Assert.Equal(reward.Xp, reward.After.TotalXp - reward.Before.TotalXp);
        Assert.Contains(reward.RankUps, u => u.Muscle == MuscleGroup.Chest && u.From == RankTier.Silver && u.To == RankTier.Platinum);
    }

    [Fact]
    public void Challenges_rotate_but_always_include_the_weekly_target()
    {
        var byId = All.ToDictionary(e => e.Id);
        var ids = Enumerable.Range(0, 9)
            .SelectMany(i => WeeklyChallenges.For(new DateOnly(2026, 1, 5).AddDays(7 * i), [], byId, [], new AppSettings()))
            .ToList();
        Assert.Equal(27, ids.Count);
        Assert.Equal(9, ids.Count(c => c.Id == "workouts"));
        Assert.Equal(7, ids.Select(c => c.Id).Distinct().Count());
        Assert.All(ids, c => Assert.False(c.Done && c.Id != "volume"));
    }
}
