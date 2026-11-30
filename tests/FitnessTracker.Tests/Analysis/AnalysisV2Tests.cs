using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;
using static FitnessTracker.Tests.TestData;

namespace FitnessTracker.Tests.Analysis;

public class TimeRangeTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    [Theory]
    [InlineData(TimeRange.Weeks4, 2026, 11, 2)]
    [InlineData(TimeRange.Months3, 2026, 8, 30)]
    [InlineData(TimeRange.Months6, 2026, 5, 30)]
    [InlineData(TimeRange.Year1, 2025, 11, 30)]
    public void Start_dates(TimeRange r, int y, int m, int d) => Assert.Equal(new DateOnly(y, m, d), TimeRanges.From(r, Today));

    [Fact]
    public void All_has_no_start() => Assert.Null(TimeRanges.From(TimeRange.All, Today));
}

public class MetricHistoryTests
{
    private static IReadOnlyList<Workout> History() =>
    [
        Workout(Day(2026, 9, 1), Bench, (80, 5), (80, 5)),      // e1RM 93.33, top 80, vol 800, reps 10
        Workout(Day(2026, 9, 8), Bench, (85, 3), (70, 10)),     // e1RM 93.5 (85x3), top 85, vol 955, reps 13
        Workout(Day(2026, 10, 1), Bench, (85, 5)),              // e1RM 99.17, top 85, vol 425, reps 5
    ];

    [Fact]
    public void Each_metric_has_one_value_per_session()
    {
        var w = History();
        Assert.Equal([93.33m, 93.5m, 99.17m], ProgressionAnalyzer.MetricHistory(w, Bench.Id, ExerciseMetric.EstimatedOneRepMax, null).Select(p => p.Value));
        Assert.Equal([80m, 85m, 85m], ProgressionAnalyzer.MetricHistory(w, Bench.Id, ExerciseMetric.TopWeight, null).Select(p => p.Value));
        Assert.Equal([800m, 955m, 425m], ProgressionAnalyzer.MetricHistory(w, Bench.Id, ExerciseMetric.Volume, null).Select(p => p.Value));
        Assert.Equal([10m, 13m, 5m], ProgressionAnalyzer.MetricHistory(w, Bench.Id, ExerciseMetric.TotalReps, null).Select(p => p.Value));
    }

    [Fact]
    public void Records_are_strict_improvements_over_all_history_first_is_not_a_record()
    {
        var w = History();
        Assert.Equal([false, true, true], ProgressionAnalyzer.MetricHistory(w, Bench.Id, ExerciseMetric.EstimatedOneRepMax, null).Select(p => p.IsRecord));
        Assert.Equal([false, true, false], ProgressionAnalyzer.MetricHistory(w, Bench.Id, ExerciseMetric.TopWeight, null).Select(p => p.IsRecord));
    }

    [Fact]
    public void From_filters_points_but_records_still_compare_with_earlier_history()
    {
        var points = ProgressionAnalyzer.MetricHistory(History(), Bench.Id, ExerciseMetric.TopWeight, new DateOnly(2026, 9, 5));
        Assert.Equal(2, points.Count);
        Assert.True(points[0].IsRecord);   // 85 > 80 from before the range
        Assert.False(points[1].IsRecord);
    }
}

public class TrendTests
{
    private static (DateOnly, decimal) P(int day, decimal v) => (new DateOnly(2026, 1, 1).AddDays(day), v);

    [Fact]
    public void Fits_a_straight_line()
    {
        var t = Trend.Fit([P(0, 100), P(10, 101), P(20, 102), P(30, 103)])!;
        Assert.Equal(0.1, (double)t.SlopePerDay, 6);
        Assert.Equal(3.044, (double)t.PerMonth, 3);
        Assert.Equal(105m, Math.Round(t.ValueAt(new DateOnly(2026, 1, 1).AddDays(50)), 4));
    }

    [Fact]
    public void Needs_three_points_over_a_week()
    {
        Assert.Null(Trend.Fit([P(0, 100), P(10, 101)]));
        Assert.Null(Trend.Fit([P(0, 100), P(2, 101), P(5, 102)]));
        Assert.NotNull(Trend.Fit([P(0, 100), P(3, 101), P(7, 102)]));
    }

    [Fact]
    public void Same_day_points_do_not_divide_by_zero()
    {
        Assert.Null(Trend.Fit([P(0, 100), P(0, 101), P(0, 102)]));
    }
}

public class GoalForecastTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    private static List<Workout> Rising() => Enumerable.Range(0, 6)
        .Select(i => Workout(Day(2026, 10, 5).AddDays(i * 10), Bench, (90m + i * 2.5m, 1))).ToList(); // e1RM 90 → 102.5

    [Fact]
    public void Projects_date_when_moving_toward_target()
    {
        var goal = new Goal { Type = GoalType.ExerciseOneRepMax, ExerciseId = Bench.Id, StartValue = 90, TargetValue = 110 };
        var date = GoalForecast.Estimate(goal, Rising(), [], Today);
        Assert.NotNull(date);
        // +2.5 kg per 10 days; 7.5 kg left from 102.5 on Nov 24 → ~30 days later
        Assert.InRange(date!.Value, new DateOnly(2026, 12, 15), new DateOnly(2027, 1, 5));
    }

    [Fact]
    public void Null_when_reached_flat_or_too_far()
    {
        var reached = new Goal { Type = GoalType.ExerciseOneRepMax, ExerciseId = Bench.Id, StartValue = 90, TargetValue = 100 };
        Assert.Null(GoalForecast.Estimate(reached, Rising(), [], Today));
        var far = new Goal { Type = GoalType.ExerciseOneRepMax, ExerciseId = Bench.Id, StartValue = 90, TargetValue = 400 };
        Assert.Null(GoalForecast.Estimate(far, Rising(), [], Today));
        var flat = Enumerable.Range(0, 5).Select(i => Workout(Day(2026, 10, 5).AddDays(i * 10), Bench, (90m, 1))).ToList();
        var g = new Goal { Type = GoalType.ExerciseOneRepMax, ExerciseId = Bench.Id, StartValue = 90, TargetValue = 100 };
        Assert.Null(GoalForecast.Estimate(g, flat, [], Today));
    }

    [Fact]
    public void Body_weight_goal_uses_measurements_going_down()
    {
        var ms = Enumerable.Range(0, 5).Select(i => new BodyMeasurement { Date = new DateOnly(2026, 10, 1).AddDays(i * 14), WeightKg = 90 - i }).ToList(); // 90 → 86
        var goal = new Goal { Type = GoalType.BodyWeight, StartValue = 90, TargetValue = 84 };
        var date = GoalForecast.Estimate(goal, [], ms, Today);
        Assert.NotNull(date);
        Assert.True(date > Today);
        var up = new Goal { Type = GoalType.BodyWeight, StartValue = 80, TargetValue = 95 };
        Assert.Null(GoalForecast.Estimate(up, [], ms, Today));
    }

    [Fact]
    public void Workouts_per_week_has_no_forecast()
    {
        Assert.Null(GoalForecast.Estimate(new Goal { Type = GoalType.WorkoutsPerWeek, TargetValue = 4 }, Rising(), [], Today));
    }
}

public class RepMaxTableTests
{
    [Fact]
    public void Inverse_epley()
    {
        var t = RepMaxTable.From(120m, [1, 5, 10]);
        Assert.Equal(120m, t[0].WeightKg);
        Assert.Equal(102.86m, Math.Round(t[1].WeightKg, 2));   // 120 / (1 + 5/30)
        Assert.Equal(90m, Math.Round(t[2].WeightKg, 2));       // 120 / (1 + 10/30)
        Assert.Equal([1, 5, 10], t.Select(r => r.Reps));
    }

    [Fact]
    public void Zero_e1rm_gives_zeros() => Assert.All(RepMaxTable.From(0m, [1, 5]), r => Assert.Equal(0m, r.WeightKg));
}

public class BestByRepsTests
{
    [Fact]
    public void Heaviest_set_with_at_least_r_reps()
    {
        var w = new[]
        {
            Workout(Day(2026, 9, 1), Bench, (100, 1), (90, 5), (70, 12)),
            Workout(Day(2026, 9, 8), Bench, (95, 3)),
        };
        var best = PersonalRecordAnalyzer.BestByReps(w, Bench.Id, [1, 3, 5, 8, 12, 15]);
        Assert.Equal(100m, best[0].Set!.WeightKg);
        Assert.Equal(95m, best[1].Set!.WeightKg);
        Assert.Equal(90m, best[2].Set!.WeightKg);
        Assert.Equal(70m, best[3].Set!.WeightKg);   // 8 reps: only the 12-rep set qualifies
        Assert.Equal(70m, best[4].Set!.WeightKg);
        Assert.Null(best[5].Set);
    }
}

public class StrengthTotalTests
{
    private static readonly Exercise Deadlift = new() { Id = Guid.NewGuid(), Name = "Kreuzheben", MuscleGroup = MuscleGroup.Back };

    [Fact]
    public void Starts_when_all_lifts_have_data_and_uses_best_so_far()
    {
        var w = new[]
        {
            Workout(Day(2026, 9, 1), Bench, (100, 1)),
            Workout(Day(2026, 9, 2), Squat, (140, 1)),
            Workout(Day(2026, 9, 3), Deadlift, (180, 1)),   // total 420
            Workout(Day(2026, 9, 8), Bench, (95, 1)),       // bench worse → still 420
            Workout(Day(2026, 9, 9), Squat, (150, 1)),      // 430
        };
        var ms = new[] { new BodyMeasurement { Date = new DateOnly(2026, 9, 5), WeightKg = 86 } };
        var h = StrengthTotal.History(w, ms, [Bench.Id, Squat.Id, Deadlift.Id]);
        Assert.Equal([420m, 420m, 430m], h.Select(p => p.TotalKg));
        Assert.Null(h[0].Relative);                  // no body weight measured yet on Sep 3
        Assert.Equal(5m, Math.Round(h[2].Relative!.Value, 2));
    }

    [Fact]
    public void Empty_until_every_lift_trained() =>
        Assert.Empty(StrengthTotal.History([Workout(Day(2026, 9, 1), Bench, (100, 1))], [], [Bench.Id, Squat.Id]));
}

public class TrainingHeatmapTests
{
    private static readonly DateOnly Today = new(2026, 11, 26); // Thursday

    [Fact]
    public void Weeks_by_days_with_counts()
    {
        var w = new[]
        {
            Workout(Day(2026, 11, 24, 8), Bench, (50, 5)),
            Workout(Day(2026, 11, 24, 18), Squat, (50, 5)),
            Workout(Day(2026, 11, 2), Bench, (50, 5)),
        };
        var map = TrainingHeatmap.Build(w, Today, 4);
        Assert.Equal(4, map.Weeks.Count);
        Assert.Equal(new DateOnly(2026, 11, 2), map.Weeks[0].Start);
        Assert.Equal(1, map.Weeks[0].Days[0]);
        Assert.Equal(2, map.Weeks[3].Days[1]);
        Assert.Equal(3, map.Total);
        Assert.Equal(0.75m, map.AveragePerWeek);
    }
}

public class ExerciseOverviewTests
{
    [Fact]
    public void Cards_with_sparkline_change_and_order()
    {
        var w = new List<Workout>
        {
            Workout(Day(2026, 9, 1), Bench, (80, 1)),
            Workout(Day(2026, 10, 1), Bench, (100, 1)),
            Workout(Day(2026, 11, 20), Squat, (120, 1)),
        };
        var cards = ExerciseOverview.Build(w, All, TimeRange.All, new DateOnly(2026, 11, 30));
        Assert.Equal([Squat.Id, Bench.Id], cards.Select(c => c.Exercise.Id));
        var bench = cards[1];
        Assert.Equal([80m, 100m], bench.Sparkline);
        Assert.Equal(25m, bench.ChangePercent);
        Assert.Equal(100m, bench.CurrentE1Rm);
        Assert.Equal(new DateOnly(2026, 10, 1), bench.LastTrained);
        Assert.Null(cards[0].ChangePercent); // single session
    }

    [Fact]
    public void Range_limits_sparkline_and_change()
    {
        var w = Enumerable.Range(0, 20).Select(i => Workout(Day(2026, 1, 5).AddDays(i * 15), Bench, (60m + i, 1))).ToList();
        var card = ExerciseOverview.Build(w, All, TimeRange.Months3, new DateOnly(2026, 11, 30)).Single();
        Assert.True(card.Sparkline.Count <= 12);
        Assert.All(card.Sparkline, v => Assert.True(v >= 73m));
    }
}
