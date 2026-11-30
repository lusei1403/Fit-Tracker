# Progress analysis v2: design

Date: 2026-11-30 · Status: the owner approved all ten proposed features ("ja alle"). Details are the builder's calls (marked).

## Intent
Make Fortschritt the place to *understand* training: trends over a chosen period, records in context, and
concrete numbers for the next session. It must look as good as the Eisen dashboard and stay readable at 320 px
and with large system fonts.

## Features → Core API (all pure functions, xUnit-tested)
1. **Time range:** `TimeRange { Weeks4, Months3, Months6, Year1, All }`; `TimeRanges.From(range, today) : DateOnly?`.
2. **Metric switch:** `ExerciseMetric { EstimatedOneRepMax, TopWeight, Volume, TotalReps }`;
   `ProgressionAnalyzer.MetricHistory(workouts, exerciseId, metric, from) : IReadOnlyList<MetricValue(Date, WorkoutId, Value, IsRecord)>`.
   IsRecord = strictly above every earlier session in *all* history (the first session is not a record). Warm-ups are excluded as usual.
3. **Trend:** `Trend.Fit(IReadOnlyList<(DateOnly, decimal)>) : TrendLine?` (least squares; needs ≥ 3 points spanning ≥ 7 days),
   with `PerMonth` (slope × 30.44) and `ValueAt(date)`. Shown as a dashed line plus "+2,1 kg/Monat".
4. **Goal forecast:** `GoalForecast.Estimate(goal, workouts, measurements, today) : DateOnly?`, using the trend of the last 90 days
   (e1RM, top weight or body weight). Null if not moving toward the target, already reached, too little data, or more than 2 years away.
   Shown on goal bars ("Prognose: ca. März 2027") and on the exercise page.
5. **Rep table:** `RepMaxTable.From(e1Rm, [1,3,5,8,10,12])`, the inverse of Epley (1 rep = e1RM), rounded *down* to 0.5 kg in the UI (call).
6. **Best per rep count:** `PersonalRecordAnalyzer.BestByReps(workouts, exerciseId, [1,3,5,8,10,12])`: the heaviest set with
   **at least** r reps (a 5-rep set also proves 3 reps) (call).
7. **Strength total:** `StrengthTotal.History(workouts, measurements, liftIds)`: at each session date where one of the lifts was trained,
   the sum of each lift's best e1RM so far, starting once all lifts have data. Relative = total ÷ latest body weight on or before that date.
   Lifts = seeded Bankdrücken, Kniebeuge, Kreuzheben (fixed ids) (call).
8. **Compare two exercises:** the exercise page's chart gets an optional second exercise (same metric and range). Two-series colors are the
   validated blue/orange pair with a legend.
9. **Heatmap:** `TrainingHeatmap.Build(workouts, today, weeks: 26)` (weeks × Mon–Sun counts, oldest first) plus
   `AveragePerWeek` over the same span. Rendered as a CSS grid, accent intensity in 4 steps, with an accessible summary.
10. **Overview cards:** `ExerciseOverview.Build(workouts, exercises, range, today)`: per trained exercise the last date, current best e1RM,
    sparkline values (≤ 12 sessions in range), change in % over the range, and the stagnant flag. Ordered by last trained.

## UI
- Fortschritt has three tabs: **Übungen** (cards with an inline-SVG sparkline and trend arrow) · **Volumen** (existing charts, plus the range)
  · **Gesamt** (strength total, absolute and relative, heatmap, average per week).
- `/progress/{exerciseId}`: range chips, metric switch, main chart (value line + record markers + dashed trend + optional comparison),
  trend text, goal forecast, record tiles, best-by-reps table, rep table, sessions table.
- The old `/progress?exercise=` links still work (redirect to the new page).

## Non-goals
Cardio, sharing images, editing goals.
