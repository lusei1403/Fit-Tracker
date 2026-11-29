# Redesign "Eisen" + 10 new features: design

Date: 2026-11-29 · Status: approved in conversation (direction A, German UI, all 10 features, plan mode selectable)

## Intent

The app works but looks generic and lacks what a "real" gym tracker offers. The owner (single user,
phone at the gym) wants:

1. A distinctive look: direction **A "Eisen"** from the design canvas
   (design canvas, not part of this repository). That means dark first, condensed uppercase display type, big
   numbers and a neon-lime accent.
2. A **German** UI.
3. Ten features: rest timer, workout plans, set check-off and set types, plate calculator, progression tip,
   body weight and measurements, goals, training calendar, muscle overview, and a monthly review.
4. A security review of the result.

## Goals

- Every feature works offline and keeps data on the device, like the rest of the app.
- Existing data (IndexedDB and v1 backups) is carried over automatically. Nothing is lost.
- All new logic lives in `FitnessTracker.Core` with xUnit tests. The UI stays thin.
- The training screen stays fast to use with large touch targets (at least 44 px), and works at 320–430 px widths.

## Non-goals

- Cardio (time and distance). It needs a data-model change and is deferred.
- The AI coach, cloud sync, multiple users and multiple languages. German strings are hard-coded with no i18n framework.
- Background alarms when the screen is locked. Browsers don't allow this reliably, and iOS barely allows it.

## Anti-goals (a failure even if it "works")

- Losing or corrupting existing workouts during migration.
- Warm-up sets inflating PRs, volume or e1RM.
- A rest timer that drifts or resets when the app is reloaded or backgrounded.
- External requests at runtime (fonts from a CDN, trackers). The app must stay fully self-contained.

## Approaches considered

1. **Extend the current architecture** (chosen). New Core models, services and analyzers with tests, new IndexedDB stores, and
   a restyle through the existing CSS token system plus new components. This reuses the tested foundation and the
   migration is small.
2. Rewrite the UI on a component library (MudBlazor or Radzen). Its look fights direction A, it is heavy for WASM on a
   phone, and it throws away working, tested UI.
3. Rest timer driven by Service Worker notifications. It isn't reliable on iOS, needs notification permission, and
   adds complexity for little gain. Instead the timer is in-app and based on timestamps.

## Design decisions

### Look ("Eisen")
- Tokens (dark default): bg `#0E0F0C`, surface `#1A1C17`, surface-2 `#24271F`, border `#2C2F27`, text `#F2F3EE`,
  muted `#9A9E92`, accent `#C8F031` with ink `#0E0F0C` on it, warning/warm-up `#FFB020`, danger/low `#FF8A5B`.
- There is a light variant of A (theme setting System/Light/Dark stays). Its tokens: bg `#F3F4EF`, surface `#FFFFFF`,
  text `#0E0F0C`, accent fill `#C8F031` (text on it `#0E0F0C`), and a darker accent for text and links (`#4A6B00`) so it keeps 4.5:1.
- Type: **Barlow Condensed** 600/700/800 for headings, numbers and buttons (uppercase), and **Inter** 400–700 for body text.
  Both are **self-hosted** woff2 files (OFL) in the UI library, so the service worker caches them.
- Corners are 6 px, borders are 1 px hairlines, and there are no shadows in dark mode.
- Charts keep validated colors. Series 1 is the lime accent where it is a single series. Two-series charts are revalidated.

### Language and locale
- All UI text is German. Culture is `de-DE` for dates and numbers (decimal comma). Inputs accept both `,` and `.`.

### Data model changes (Core)
- `SetEntry`: add `SetType Type` (`Working` by default, `Warmup`, `Drop`) and `bool IsCompleted` (defaults to **true**
  when absent in stored or imported JSON, so old data counts as done).
- `Exercise`: add `int? RestSeconds` (falls back to the global default).
- `Workout`: add `Guid? TemplateId` (the plan it was started from).
- New `WorkoutTemplate` (plan): Id, Name, Order, a list of `TemplateExercise` (ExerciseId, Order, Sets, TargetReps, RestSeconds?).
- New `BodyMeasurement`: Id, Date, WeightKg?, BodyFatPercent?, and cm values for Waist, Chest, Arm, Thigh and Hip (all optional,
  at least one set, each positive and within sane bounds).
- New `Goal`: Id, Type (`ExerciseOneRepMax`, `ExerciseHeaviest`, `BodyWeight`, `WorkoutsPerWeek`), ExerciseId?, TargetValue,
  StartValue, CreatedAt, Deadline?. Progress = (current − start) / (target − start), clamped to 0–100 %. This works for
  decreasing targets such as body weight too. A goal counts as reached when current reaches the target.
- `AppSettings`: add `PlanMode` (`Flexible` | `Rotation`), `DefaultRestSeconds` (default 120), `BarWeightKg`
  (default 20), and `List<Guid> RotationOrder`.
- Storage: new repositories `ITemplateRepository`, `IGoalRepository` and `IMeasurementRepository`. IndexedDB version 2 adds
  the stores `templates`, `goals` and `measurements` (the upgrade only adds stores, so existing data is untouched).
- Backup format **v2** includes templates, goals and measurements. Import accepts v1 (with the new lists empty) and v2, and
  validates everything before writing, as it does today.

### Feature behaviour
1. **Rest timer:** checking off a working or drop set starts the timer (exercise RestSeconds, then the default). It is stored as an
   *end timestamp* in memory and in localStorage, so it survives a reload. Controls: −15 s, +15 s, Skip. At zero it vibrates
   (where supported) and shows "Pause vorbei". It is visible on the training screen as the banner from the mockup.
2. **Plans:** CRUD under Mehr → Pläne. Starting a plan creates the workout with each exercise and its target number of sets,
   prefilled with suggestions. **Plan mode** is a setting:
   - *Rotation:* the dashboard's primary button is "‹Next plan› starten". Next is the plan after the template of the most
     recent completed workout in `RotationOrder` (it wraps around), or the first plan if none has been used.
   - *Flexible:* the primary button opens the plan picker (plans plus "Leeres Training").
   - With no plans, both modes show "Training starten" (an empty workout).
3. **Set check-off and types:** each set row has a check button. Tapping the set number cycles its type: Working → Warm-up (A) → Drop (D).
   Warm-ups are excluded from PRs, volume, e1RM, stagnation and muscle counts. On finish, if there are unchecked
   sets, a dialog asks "Löschen" (default) or "Als erledigt übernehmen".
4. **Plate calculator:** shown for barbell exercises. It computes plates per side for the current weight, with the bar weight from settings,
   using kg plates 25/20/15/10/5/2.5/1.25 or lb plates 45/35/25/10/5/2.5 (greedy). It shows a remainder warning when the weight can't be loaded
   exactly, and handles weights below the bar.
5. **Progression tip:** per exercise, based on the last completed session. If every completed working set reached its target
   reps (the plan's TargetReps, or without a plan the reps of that session's first working set), it suggests +increment:
   2.5 kg for barbell, 2 kg for dumbbell, 5 kg for machine/cable/other, +1 rep for bodyweight (lb: 5/5/10). If the
   exercise is stagnant, it suggests a deload to 90 % (rounded to the increment). An "Übernehmen" button applies the weight to all
   unchecked working sets of that exercise.
6. **Body:** Mehr → Körper. Add, edit and delete measurements. A line chart per metric, and latest values with the change against
   30 days ago.
7. **Goals:** CRUD, with a progress bar on the dashboard (up to 2, closest to done first) and on the goals page. A WorkoutsPerWeek goal
   drives the "Woche x/y" tile.
8. **Calendar:** month grid in Verlauf (a list/calendar toggle). Training days are marked and tapping one opens its workout(s). The dashboard shows the
   current week strip from the mockup.
9. **Muscle overview:** working sets per group this week, grouped into 6: Brust; Rücken; Schultern; Arme (biceps and triceps);
   Beine (quads, hamstrings, glutes, calves); Rumpf (core). Full body counts once toward every group. A group is flagged "zu wenig" when this
   week's sets are below 40 % of its average over the previous 4 weeks *and* that average is at least 4 sets. The flag only shows from Thursday on,
   so early-week emptiness isn't nagged.
10. **Monthly review:** `/rueckblick/{yyyy-MM}`, reached from the dashboard card in the first 7 days of a month and from Verlauf. It shows
    workouts, total sets, volume, training time, new PRs, the most-trained exercise, and the change against the previous month in %.

### Security (part of done)
- Review the threat surface: imported JSON (untrusted), rendered user text, JS interop, service worker caching, GitHub
  workflow permissions, dependencies.
- Add a strict **Content-Security-Policy** meta tag (self only, plus the `wasm-unsafe-eval` that Blazor needs, and
  `unsafe-inline` styles that Blazor and ApexCharts need), and `referrer` no-referrer.
- Limits on import size and counts, so a huge file can't freeze or overfill the app.
- `dotnet list package --vulnerable` stays clean; Dependabot is already on.

## Left to the builder
- Exact layout of the secondary pages (Pläne, Körper, Ziele, Rückblick) within the Eisen style.
- Copy wording beyond the labels named here.
- Chart details, following the existing dataviz rules.
