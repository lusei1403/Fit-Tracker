# Eisen Redesign + 10 Features Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Restyle the app to direction A "Eisen" in German, and add the rest timer, plans, set check-off and types, plate calculator, progression tip, body measurements, goals, calendar, muscle overview, monthly review and a security pass.

**Architecture:** The existing layering stays. Core holds models, analyzers and services, all xUnit-tested. Web implements the new repositories on IndexedDB v2. UI is restyled through CSS tokens plus new pages and components. Data migration is additive: new JSON fields get safe defaults and new stores are added.

**Tech Stack:** .NET 8, Blazor WASM PWA, IndexedDB, Blazor-ApexCharts 6.0.2, xUnit, Playwright (verification only).

**Spec:** `docs/superpowers/specs/2026-11-29-redesign-and-features-design.md`

## Global Constraints

- UI copy is German and the culture is `de-DE`. Inputs accept `,` and `.`.
- Eisen tokens, exactly as in the spec (dark: bg `#0E0F0C`, surface `#1A1C17`, surface-2 `#24271F`, border `#2C2F27`, text `#F2F3EE`, muted `#9A9E92`, accent `#C8F031`, accent ink `#0E0F0C`, warm-up `#FFB020`, low `#FF8A5B`; light: bg `#F3F4EF`, surface `#FFFFFF`, text `#0E0F0C`, accent-text `#4A6B00`).
- Fonts are self-hosted woff2 (Barlow Condensed 600/700/800, Inter 400–700) with no runtime requests to other hosts.
- Touch targets are at least 44 px. There is no horizontal overflow at 320 px.
- Warm-up sets and uncompleted sets are excluded from PRs, volume, e1RM, stagnation, suggestions-from-history and muscle counts.
- Old data: a missing `isCompleted` means `true`, a missing `type` means `Working`, and a backup with `formatVersion` 1 still imports.
- Every Core change ships with tests, and `dotnet test` stays green after every task.

## Review Focus

1. **Legacy data** (IndexedDB records and v1 backups without the new fields) loads, counts as completed working sets, and keeps analytics unchanged. Test it in Task 1 and Task 7.
2. **Plan deleted while in rotation or still referenced by a workout.** Rotation skips missing ids and the workout keeps working. Test it in Task 2.
3. **Goal where start == target, or a decreasing target.** No division by zero, and the result is clamped to 0–100 %. Test it in Task 5.
4. **Plate calculator edge weights**: below the bar, exactly the bar, unloadable remainders, lb. Test it in Task 3.
5. **Rest timer across reload and clock changes.** Remaining time comes from the end timestamp and is never negative. Test it in Task 8.

---

### Task 1: Set types, check-off and analytics filtering

**Files:**
- Modify: `src/FitnessTracker.Core/Models/Workout.cs`, `Models/Enums.cs`, `Models/AppSettings.cs`, `Models/Exercise.cs`
- Modify: `src/FitnessTracker.Core/Analysis/ExerciseSession.cs` (Sessions.ForExercise), `VolumeAnalyzer.cs`, `Services/SetSuggestions.cs`, `Services/WorkoutService.cs`
- Test: `tests/FitnessTracker.Tests/Analysis/SetTypeFilteringTests.cs`, `Services/WorkoutServiceTests.cs`

**Interfaces:**
- Produces: `enum SetType { Working, Warmup, Drop }`; `SetEntry.Type` (default `Working`); `SetEntry.IsCompleted` (initializer `= true`); `SetEntry.CountsForStats => IsCompleted && Type != SetType.Warmup` ([JsonIgnore]); `Exercise.RestSeconds : int?`; `Workout.TemplateId : Guid?`; `enum PlanMode { Flexible, Rotation }`; `AppSettings.PlanMode`, `DefaultRestSeconds = 120`, `BarWeightKg = 20m`, `RotationOrder : List<Guid>`.
- Produces: `WorkoutService.SetCompletedAsync(Workout, SetEntry, bool)`, `CycleSetTypeAsync(Workout, SetEntry)` (Working → Warmup → Drop → Working), `FinishAsync(Workout, bool keepUncompleted)` (false = drop unchecked sets), `CountUncompleted(Workout) : int`.

- [ ] Step 1: Write failing tests:
  - `Legacy_json_without_new_fields_is_completed_working`: deserialize `{"id":"…","order":0,"weightKg":100,"reps":5}` with `JsonDefaults.Options`, then assert `IsCompleted == true` and `Type == Working`.
  - `Warmups_excluded_from_sessions_volume_and_records`: a session with 40×10 warm-up and 100×5 working gives `BestEstimatedOneRepMax == 116.666…`, `WorkoutVolume == 500`, and heaviest == 100.
  - `Uncompleted_sets_excluded`: the same idea with `IsCompleted=false`.
  - `Workout_with_only_warmups_has_no_session`: `Sessions.ForExercise` returns empty.
  - `CycleSetType_cycles`: Working→Warmup→Drop→Working.
  - `Finish_drops_unchecked_by_default_and_keeps_when_asked`: two of three checked, `FinishAsync(w, false)` leaves 2 sets, and `FinishAsync(w, true)` leaves 3, all completed.
  - `New_sets_start_uncompleted`: `AddSetAsync` and `CopyLastSetAsync` give `IsCompleted == false`, and the type is copied from the previous set.
  - `Suggestion_ignores_warmups_of_last_session_when_positioning`: the warm-up keeps index 0, and the suggestion copies the type.
- [ ] Step 2: Run `dotnet test`. Expect FAIL (compile errors on the new members).
- [ ] Step 3: Implement. `Sessions.ForExercise` filters sets with `CountsForStats`, `VolumeAnalyzer.WorkoutVolume` sums `CountsForStats` sets, `SetSuggestions` copies `Type` and sets `IsCompleted=false` on the new set, and the old `FinishAsync(Workout)` becomes `FinishAsync(Workout, bool keepUncompleted = false)`.
- [ ] Step 4: Run `dotnet test`. Expect all to pass, including the existing 92.
- [ ] Step 5: Commit: "Core: set types, set check-off and stats filtering".

### Task 2: Workout plans (templates) and rotation

**Files:**
- Create: `src/FitnessTracker.Core/Models/WorkoutTemplate.cs`, `Services/TemplateService.cs`; modify `Storage/IRepositories.cs`
- Test: `tests/FitnessTracker.Tests/Services/TemplateServiceTests.cs`; add `InMemoryTemplateRepository` to `Fakes/InMemoryRepositories.cs` and wire it into `TestApp`

**Interfaces:**
- Consumes: Task 1 settings and `Workout.TemplateId`.
- Produces: `WorkoutTemplate { Guid Id; string Name; int Order; List<TemplateExercise> Exercises }`; `TemplateExercise { Guid ExerciseId; int Order; int Sets; int TargetReps; int? RestSeconds }`; `ITemplateRepository` (same shape as `IExerciseRepository`); `TemplateService(ITemplateRepository, IWorkoutRepository, IExerciseRepository, ISettingsRepository, WorkoutService)` with `GetAllAsync()`, `SaveAsync(WorkoutTemplate)` (validation: name 1–60 chars, unique case-insensitive, 1–20 exercises, Sets 1–10, TargetReps 1–100, RestSeconds 0–900), `DeleteAsync(Guid)` (also removes it from `RotationOrder`), `GetNextInRotationAsync() : WorkoutTemplate?`, `StartAsync(Guid templateId) : Workout`.

- [ ] Step 1: Write failing tests:
  - `Validation_rejects_bad_templates` (empty name, 0 sets, duplicate name).
  - `Start_creates_workout_with_target_sets_prefilled`: a template with Bench 3×5 and history 80×5 gives 3 sets of 80×5, all `IsCompleted=false`, `TemplateId` set, and Order follows the template.
  - `Start_returns_active_workout_if_one_exists`.
  - `Rotation_next_after_last_used`: rotation [A,B,C] with last completed workout from B gives C; from C gives A (wrap); with no history gives A.
  - `Rotation_skips_deleted_and_unknown_ids`: rotation [A, deleted, C] with last from A gives C.
  - `Delete_removes_from_rotation_and_keeps_workouts`.
- [ ] Step 2: Run `dotnet test`. Expect FAIL.
- [ ] Step 3: Implement. `StartAsync` uses `WorkoutService.StartAsync` and then `AddExerciseAsync`, adding sets up to `Sets` through `AddSetAsync` so suggestions apply. Skip template exercises whose exercise no longer exists.
- [ ] Step 4: Run `dotnet test`. Expect PASS.
- [ ] Step 5: Commit: "Core: workout plans and plan rotation".

### Task 3: Plate calculator

**Files:** Create `src/FitnessTracker.Core/Analysis/PlateCalculator.cs`. Test: `tests/FitnessTracker.Tests/Analysis/PlateCalculatorTests.cs`

**Interfaces:**
- Produces: `PlateLoad PlateCalculator.Calculate(decimal totalWeight, decimal barWeight, WeightUnit unit)`; `record PlateLoad(IReadOnlyList<decimal> PerSide, decimal Remainder, bool BelowBar)`. Plates: kg `25,20,15,10,5,2.5,1.25`, lb `45,35,25,10,5,2.5`. Values are in the given unit.

- [ ] Step 1: Tests: `100 kg, bar 20` gives `[25,15]`, remainder 0; `82.5 kg` gives `[25,5,1.25]`; `20` gives `[]`, not below the bar; `15` gives BelowBar; `81 kg` gives `[25,5]` with remainder 1 (total), `225 lb, bar 45` gives `[45,45]`; `0` gives BelowBar.
- [ ] Step 2: Run. Expect FAIL.
- [ ] Step 3: Implement greedy per side on `(total − bar) / 2`. Remainder = total − bar − 2·Σplates.
- [ ] Step 4: Run. Expect PASS.
- [ ] Step 5: Commit: "Core: plate calculator".

### Task 4: Progression advisor

**Files:** Create `src/FitnessTracker.Core/Analysis/ProgressionAdvisor.cs`. Test: `tests/FitnessTracker.Tests/Analysis/ProgressionAdvisorTests.cs`

**Interfaces:**
- Consumes: `Sessions`, `StagnationDetector`, `Exercise.Equipment`.
- Produces: `ProgressionAdvice? ProgressionAdvisor.Advise(IEnumerable<Workout> history, Exercise exercise, Guid currentWorkoutId, int? targetReps, WeightUnit unit)`; `record ProgressionAdvice(AdviceKind Kind, decimal SuggestedWeightKg, int? SuggestedReps, decimal LastWeightKg, int LastReps, int LastSets)`; `enum AdviceKind { Increase, AddRep, Deload, Repeat }`. Increments: kg Barbell 2.5, Dumbbell 2, other 5; lb 5/5/10 (converted to kg); Bodyweight gives AddRep.

- [ ] Step 1: Tests: last session 3×5@80, all completed, target 5 → Increase to 82.5; one set 4 reps → Repeat at 80; no target uses the first working set's reps; dumbbell 26 → 28; bodyweight 0 kg×8 → AddRep 9; stagnant history → Deload to 72.5 (90 % of 80 rounded down to 2.5); no history → null; the current workout is excluded; lb unit, barbell 135 lb → +5 lb in kg.
- [ ] Step 2: Run. Expect FAIL.
- [ ] Step 3: Implement. Stagnation is checked first. Rounding: `Math.Floor(x / inc) * inc`.
- [ ] Step 4: Run. Expect PASS.
- [ ] Step 5: Commit: "Core: progression advice".

### Task 5: Body measurements and goals

**Files:** Create `Models/BodyMeasurement.cs`, `Models/Goal.cs`, `Services/MeasurementService.cs`, `Services/GoalService.cs`, `Analysis/GoalProgress.cs`; modify `Storage/IRepositories.cs`. Tests: `Services/MeasurementServiceTests.cs`, `Analysis/GoalProgressTests.cs`. Add fakes.

**Interfaces:**
- Produces: `BodyMeasurement { Guid Id; DateOnly Date; decimal? WeightKg; decimal? BodyFatPercent; decimal? WaistCm, ChestCm, ArmCm, ThighCm, HipCm }`; `IMeasurementRepository`, `IGoalRepository`; `Goal { Guid Id; GoalType Type; Guid? ExerciseId; decimal TargetValue; decimal StartValue; DateTime CreatedAt; DateOnly? Deadline }`; `enum GoalType { ExerciseOneRepMax, ExerciseHeaviest, BodyWeight, WorkoutsPerWeek }`; `GoalStatus GoalProgress.Evaluate(Goal, IReadOnlyList<Workout>, IReadOnlyList<BodyMeasurement>, DateOnly today)`; `record GoalStatus(decimal Current, decimal Percent, bool Reached)`; `MeasurementService.SaveAsync/DeleteAsync/GetAllAsync` (newest first) and `MetricSeries(measurements, Func<BodyMeasurement, decimal?>)`; `GoalService.SaveAsync/DeleteAsync/GetAllAsync`, `CreateAsync(GoalType, Guid?, decimal target, DateOnly? deadline)`, which sets StartValue to the current value.
- Validation: measurement needs at least one value; weight 20–400 kg; body fat 2–70 %; cm 10–300. Goal target > 0; exercise goals need an existing ExerciseId; WorkoutsPerWeek 1–14.

- [ ] Step 1: Tests: measurement validation (empty → error, weight 10 → error); `Evaluate` 1RM goal start 90, target 100, current 95 → 50 %; body weight start 90, target 80, current 85 → 50 %; current past target → 100 % and Reached; start == target → 100 % if reached else 0, with no exception; WorkoutsPerWeek current = `ConsistencyAnalyzer.WorkoutsInWeek`; percent is clamped to 0–100 when moving the wrong way.
- [ ] Step 2: Run. Expect FAIL.
- [ ] Step 3: Implement. Current values: ExerciseOneRepMax comes from `PersonalRecordAnalyzer.GetRecords(...).BestEstimatedOneRepMax`, ExerciseHeaviest from `.HeaviestWeight`, BodyWeight is the latest measurement with a weight.
- [ ] Step 4: Run. Expect PASS.
- [ ] Step 5: Commit: "Core: body measurements and goals".

### Task 6: Muscle overview, calendar and monthly review

**Files:** Create `Analysis/MuscleOverview.cs`, `Analysis/MonthlyReview.cs`, `Analysis/CalendarMonth.cs`. Tests: `Analysis/MuscleOverviewTests.cs`, `Analysis/MonthlyReviewTests.cs`, `Analysis/CalendarMonthTests.cs`.

**Interfaces:**
- Produces: `enum BodyRegion { Brust, Ruecken, Schultern, Arme, Beine, Rumpf }`; `BodyRegion[] MuscleOverview.RegionsOf(MuscleGroup)` (FullBody gives all); `IReadOnlyList<RegionLoad> MuscleOverview.ForWeek(workouts, exercises, DateOnly today)`; `record RegionLoad(BodyRegion Region, int Sets, decimal PreviousFourWeekAverage, bool TooLow)`. TooLow = `today.DayOfWeek` is Thu–Sun AND avg ≥ 4 AND sets < 0.4·avg. `MonthlyReview.For(workouts, exercises, int year, int month)` returns `record MonthSummary(int Workouts, int Sets, decimal VolumeKg, TimeSpan Duration, IReadOnlyList<PersonalRecordEvent> Records, Guid? TopExerciseId, MonthSummary? Previous)` (Previous is one level deep). `CalendarMonth.Build(workouts, int year, int month)` returns `IReadOnlyList<CalendarDay>` covering full Monday–Sunday weeks; `record CalendarDay(DateOnly Date, bool InMonth, IReadOnlyList<Guid> WorkoutIds)`.

- [ ] Step 1: Tests: biceps and triceps add to Arme; FullBody adds a set to every region; warm-ups not counted; TooLow only Thu+ and only with avg ≥ 4; review counts only completed workouts in the month; duration sums Completed−Started; Previous is computed for January (wraps to December of the previous year); calendar Nov 2026 starts Mon 26 Oct and ends Sun 6 Dec, has 42 days, and two workouts on one day list both ids.
- [ ] Step 2: Run. Expect FAIL.
- [ ] Step 3: Implement.
- [ ] Step 4: Run. Expect PASS.
- [ ] Step 5: Commit: "Core: muscle overview, calendar and monthly review".

### Task 7: Backup v2 with import limits

**Files:** Modify `Services/BackupService.cs`. Test: `Services/BackupServiceTests.cs`.

**Interfaces:**
- Consumes: the repositories from Tasks 2 and 5 (constructor gains `ITemplateRepository`, `IGoalRepository`, `IMeasurementRepository`).
- Produces: `BackupDocument.CurrentFormatVersion = 2`, plus `Templates`, `Goals` and `Measurements` lists; `BackupService.MaxImportBytes = 20_000_000`, `MaxWorkouts = 20_000`.

- [ ] Step 1: Tests: v2 round trip includes all six collections; a v1 file (no new lists, `formatVersion: 1`) imports with sets completed; a template referencing a missing exercise is rejected; more than `MaxWorkouts` workouts is rejected; Replace clears templates, goals and measurements.
- [ ] Step 2: Run. Expect FAIL.
- [ ] Step 3: Implement. The Merge rules from v1 apply to the new lists, with upsert by Id.
- [ ] Step 4: Run. Expect PASS.
- [ ] Step 5: Commit: "Core: backup format v2 with import limits".

### Task 8: Rest timer logic

**Files:** Create `src/FitnessTracker.Core/Services/RestTimer.cs`. Test: `Services/RestTimerTests.cs`.

**Interfaces:**
- Produces: `RestTimer(TimeProvider)` with `Start(int seconds)`, `Adjust(int deltaSeconds)` (never below now), `Skip()`, `Restore(DateTimeOffset? endsAt)`, `DateTimeOffset? EndsAt`, `TimeSpan Remaining` (≥ 0), `bool IsRunning`, `bool IsFinished`, `double Fraction` (elapsed/total in 0..1), and `event Action? Changed`.

- [ ] Step 1: Tests: Start(120), advance 30 s → Remaining 90; Adjust(−200) → Remaining 0, IsFinished; Adjust(+15) while running adds; Restore(past) → finished, Remaining 0; Restore(future) → running; Skip → not running; the clock moving backwards never gives a negative or over-total Fraction.
- [ ] Step 2: Run. Expect FAIL.
- [ ] Step 3: Implement it as pure state over `TimeProvider`. No internal timer: the UI polls.
- [ ] Step 4: Run. Expect PASS.
- [ ] Step 5: Commit: "Core: rest timer state".

### Task 9: Web host: IndexedDB v2, fonts, CSP, de-DE

**Files:** Modify `src/FitnessTracker.Web/wwwroot/js/idb.js` (DB_VERSION 2, stores `templates`, `goals`, `measurements`), `Storage/IndexedDbRepositories.cs` (3 new repos), `Program.cs` (register them, set `CultureInfo.DefaultThreadCurrentCulture/UICulture = de-DE`), `wwwroot/index.html` (`lang="de"`, CSP meta, `<meta name="referrer" content="no-referrer">`, German boot text), `manifest.webmanifest` (lang de, Eisen colors `#0E0F0C`). Add fonts: `src/FitnessTracker.UI/wwwroot/fonts/*.woff2` plus `OFL.txt` (from npm `@fontsource/barlow-condensed`, `@fontsource/inter`, latin subset). `ui.js` sets dark/light theme-color.
- CSP: `default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self'; connect-src 'self'; worker-src 'self'; manifest-src 'self'; base-uri 'self'; form-action 'none'; object-src 'none'`.

- [ ] Step 1: Implement it.
- [ ] Step 2: Verify with a published build and Playwright. Existing v1 data (seeded in an IndexedDB v1 database first) survives the upgrade, there are no CSP violations in the console, and all requests go to the same host.
- [ ] Step 3: Commit: "Web: IndexedDB v2 stores, self-hosted fonts, CSP and German locale".

### Task 10: Eisen theme and German UI for existing screens

**Files:** Modify `src/FitnessTracker.UI/wwwroot/app.css` (tokens, type, components), `Charts/ChartStyle.cs` (lime series 1, revalidated pair), every existing page and component for German copy (`Services/Format.cs`: de-DE dates, `MuscleGroup` and `Equipment` German labels, `RecordLabel` German).
- German labels: Brust, Rücken, Schultern, Bizeps, Trizeps, Quadrizeps, Beinbeuger, Gesäß, Waden, Rumpf, Ganzkörper / Langhantel, Kurzhantel, Maschine, Kabelzug, Körpergewicht, Kettlebell, Sonstiges. Nav: Start, Verlauf, Training, Fortschritt, Mehr.

- [ ] Step 1: Add tests for the label mapping (`Format.Enum` gives the German labels above).
- [ ] Step 2: Implement the restyle and translation.
- [ ] Step 3: Verify. Build, run `dotnet test`, take Playwright screenshots at 320/390 in dark and light, check against the mockup, and confirm no overflow.
- [ ] Step 4: Commit: "UI: Eisen design and German interface".

### Task 11: Training screen: check-off, types, timer, tip, plates

**Files:** Modify `Components/WorkoutEditor.razor`, `Pages/WorkoutPage.razor`; create `Components/RestTimerBanner.razor`, `Components/PlateInfo.razor`, `Components/ProgressionTip.razor`. Register `RestTimer` as a scoped service. Persist `EndsAt` in localStorage key `ft.restEndsAt` through `ui.js`, and restore it on load.
- Behaviour: the check button calls `SetCompletedAsync`, and for a Working/Drop set it calls `timer.Start(exercise.RestSeconds ?? settings.DefaultRestSeconds)`. Tapping the set index calls `CycleSetTypeAsync`. The banner polls every 250 ms while running, and when it finishes it calls `ui.vibrate([200,100,200])` once. The tip's "Übernehmen" sets the weight of unchecked Working sets. The finish dialog uses `CountUncompleted` and offers "Löschen" or "Als erledigt übernehmen".

- [ ] Step 1: Implement it.
- [ ] Step 2: Verify with Playwright. Check a set and the timer appears. Reload and the timer still shows the right remaining time. Cycle a set to A and it excludes from volume on the detail page. Finish with unchecked sets and the dialog appears.
- [ ] Step 3: Commit: "UI: rest timer, set check-off and types, progression tip, plate calculator".

### Task 12: Plans UI and plan mode

**Files:** Create `Pages/Plans.razor` (`/plaene`), `Pages/PlanEdit.razor` (`/plaene/neu`, `/plaene/{id}`), `Components/PlanPicker.razor`; modify `Pages/Settings.razor` (plan mode, default rest 60/90/120/180/240 s, bar weight, rotation order with up/down), `Pages/More.razor`, `Pages/Dashboard.razor`, `Pages/WorkoutPage.razor` (start from plan), `Pages/ExerciseEdit.razor` (optional rest time per exercise, 0–900 s).

- [ ] Step 1: Implement it.
- [ ] Step 2: Verify. Create two plans. In Rotation mode the dashboard shows "‹Plan B› starten" after finishing plan A. In Flexible mode the picker opens.
- [ ] Step 3: Commit: "UI: workout plans and plan mode".

### Task 13: Body and goals UI

**Files:** Create `Pages/Body.razor` (`/koerper`), `Pages/MeasurementEdit.razor`, `Pages/Goals.razor` (`/ziele`), `Pages/GoalEdit.razor`, `Charts/MetricChart.razor`, `Components/GoalBar.razor`; modify `Dashboard.razor`, `More.razor`.

- [ ] Step 1: Implement it.
- [ ] Step 2: Verify. Add 3 weights to get a chart, create a bench 1RM goal, and check the dashboard bar shows the correct %.
- [ ] Step 3: Commit: "UI: body measurements and goals".

### Task 14: Calendar, muscle overview, monthly review, dashboard

**Files:** Create `Components/MonthCalendar.razor`, `Components/WeekStrip.razor`, `Components/MuscleOverviewCard.razor`, `Pages/MonthReview.razor` (`/rueckblick/{Month}` as yyyy-MM, plus month navigation); modify `History.razor` (list/calendar toggle), `Dashboard.razor` (mockup A layout: start button, 3 tiles, week strip, goals, muscles, PRs, review card on days 1–7).

- [ ] Step 1: Implement it.
- [ ] Step 2: Verify with screenshots against the mockup at 390 px, dark and light.
- [ ] Step 3: Commit: "UI: calendar, muscle overview, monthly review and new dashboard".

### Task 15: Security review, final verification, docs, push

**Files:** Modify `README.md` (features in German or English as before, plus a security notes section).

- [ ] Step 1: Run the security review: grep for `MarkupString`, `innerHTML` and `eval`; check every interop call for untrusted input; import limits; workflow permissions (least privilege, no `pull_request_target`); CSP present; `dotnet list package --vulnerable --include-transitive` is clean. Fix the findings.
- [ ] Step 2: Full verification: `dotnet test`; a published build served under a sub-path, then offline reload, migration from the old DB, and a full flow (plan → train → finish → review) in Playwright with no console errors.
- [ ] Step 3: Commit and push to `origin main` (deploys through Actions). Check the run is green.
