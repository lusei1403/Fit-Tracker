# Fitness Tracker

A personal workout log for your phone. It installs as a PWA, works offline and keeps all data
on the device. There are no accounts or servers, and it is built for one user.

- **Fast logging:** sets are pre-filled from your last session, there are large +/- steppers, and you can copy the previous set with one tap
- **Progress:** estimated 1RM over time (Epley), weekly volume per muscle group, personal records, plateau alerts
- **Dashboard:** workouts this week, weekly streak, latest PRs, volume trend
- **History:** browse, edit and delete past workouts
- **Backup:** export and import all data as JSON (merge or replace)
- Dark mode, kg/lb, and installable to the home screen

## Tech stack & structure

.NET 8, Blazor WebAssembly PWA, IndexedDB, ApexCharts (Blazor-ApexCharts), xUnit.

```
src/
  FitnessTracker.Core/    Domain models, validation, ALL analysis logic, services,
                          storage interfaces (IWorkoutRepository, IExerciseRepository,
                          ISettingsRepository). No UI or browser dependencies.
  FitnessTracker.UI/      Razor Class Library: pages, components, charts, CSS.
                          Depends only on Core + two small abstractions (IFileSaver, ui.js).
  FitnessTracker.Web/     Blazor WASM host: IndexedDB repositories, file download,
                          manifest, service worker, icons.
tests/
  FitnessTracker.Tests/   xUnit tests for Core (analysis, validation, services, backup).
```

| Core piece | What it does |
|---|---|
| `Analysis/OneRepMax` | Epley: `w × (1 + reps/30)`, where 1 rep counts as the weight itself |
| `Analysis/ProgressionAnalyzer` | Best e1RM per session, used for the line chart |
| `Analysis/VolumeAnalyzer` | Σ weight × reps per muscle group per ISO week (Mon–Sun) |
| `Analysis/PersonalRecordAnalyzer` | Heaviest weight, best e1RM, most reps; PR events (first session = baseline) |
| `Analysis/StagnationDetector` | Flags an exercise when the best e1RM of the last 4 sessions does not beat the best of all earlier sessions (needs ≥ 5 loaded sessions) |
| `Analysis/ConsistencyAnalyzer` | Workouts this week; weekly streak (the current week doesn't break it until it's over) |
| `Services/WorkoutService` | Logging flow; every change is persisted immediately |
| `Services/SetSuggestions` | Pre-fill: same set position from last session, then a copy of the previous set, then a default |
| `Services/BackupService` | JSON export/import, fully validated before anything is written |
| `Services/TrainingSummaryBuilder` | Compact training summary, intended as the payload for a future AI coach |

### Why IndexedDB (and not EF Core + SQLite in WASM)

- **Survives reloads by itself.** SQLite in WASM keeps its database in memory, so you have to copy it to
  IndexedDB/OPFS by hand. That adds failure modes and the risk of losing data if the tab is killed mid-workout.
- **Lighter.** No `wasm-tools` native build and no multi-MB SQLite/EF payload, which keeps the first load fast on a phone.
- **Small data.** Years of training fit in a few MB, so loading everything into memory and querying with LINQ is
  instant. `IndexedDbStore<T>` is a write-through cache over one object store. A workout is stored as one document
  (workout → exercises → sets), which makes each save atomic, and `replaceAll` runs in a single transaction.
- **Portable design.** Storage sits behind Core interfaces, so a MAUI app can implement them with SQLite and keep Core and UI unchanged.

The app also calls `navigator.storage.persist()` so the browser is less likely to evict the data.

## Run locally

Prerequisite: the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
dotnet run --project src/FitnessTracker.Web
```

Open the URL it prints (http://localhost:5160).

Run the tests:

```bash
dotnet test
```

Production build (the output is static files in `out/wwwroot`):

```bash
dotnet publish src/FitnessTracker.Web -c Release -o out
```

> The service worker only caches the app in a **published** build. With `dotnet run` the app always
> loads from the dev server, so test offline mode with a published build.

## Test on your phone

Browsers allow service workers and installation only on **HTTPS** (or `localhost`). Pick one option:

### A) Same Wi-Fi, quick check (no install, no offline)

```bash
dotnet run --project src/FitnessTracker.Web --launch-profile phone
```

Find your computer's LAN IP (`ipconfig` on Windows, `ipconfig getifaddr en0` on macOS, `hostname -I` on Linux)
and open `http://<that-ip>:5160` on the phone. Allow port 5160 through your firewall if it doesn't load.
Logging and storage work, but there is no "Install" option over plain http.

### B) Android + USB: full PWA on localhost

1. Enable USB debugging on the phone and connect it.
2. On the computer, open `chrome://inspect/#devices` → **Port forwarding** → add `5160` → `localhost:5160`.
3. Run the app (`dotnet run --project src/FitnessTracker.Web`) and open `http://localhost:5160` in Chrome on the phone.
   `localhost` counts as secure, so you can install it and debug it.

### C) Deploy to GitHub Pages (recommended for daily use, free HTTPS)

The repo has `.github/workflows/deploy.yml`, which tests, publishes and deploys on every push to `main`.

1. Push the repository to GitHub.
2. Go to **Settings → Pages → Build and deployment → Source: GitHub Actions**.
3. Push to `main` (or run the workflow manually). The app goes live at `https://<user>.github.io/<repo>/`.
4. On the phone, open that URL:
   - **Android/Chrome:** menu → *Install app*.
   - **iPhone/Safari:** Share → *Add to Home Screen*.

The workflow sets `<base href>` to `/<repo>/`, adds a `404.html` for deep links, and adds `.nojekyll`.
Any static host works the same way (Azure Static Web Apps, Netlify, Cloudflare Pages). Serve `out/wwwroot`
and rewrite unknown paths to `index.html`.

**Updates:** a new deployment is picked up the next time the app starts with a connection. Close and reopen it once to load the new version.

## Your data

- Everything is stored in IndexedDB **in that browser on that device**. A different browser or phone starts empty.
- Clearing site data, or uninstalling the browser or PWA, deletes it. **Export a backup regularly**
  (*More → Settings & backup*). On phones the export opens the share sheet, so you can save it to Drive or Files.
  The dashboard reminds you if your last backup is more than 14 days old.
- iOS can clear storage for sites you haven't used in a while. Adding the app to the home screen protects against that.
- Import validates the whole file first and changes nothing if it's invalid. *Merge* adds or overwrites by id
  (exercises with the same name map onto your existing ones). *Replace all* swaps out everything.
- Weights are stored in kg. The kg/lb setting only affects display and input.

## Designed for later

- **AI coach:** `TrainingSummaryBuilder.Build(...)` already produces a compact, serializable summary
  (recent sessions per exercise, e1RM, plateau flags, weekly volume). A future `ICoachService` in Core can send it
  to the Claude API and show the suggestions in the UI. The API key should go through a small backend proxy, never into the WASM bundle.
- **.NET MAUI Blazor Hybrid:** create a MAUI Blazor project, reference `FitnessTracker.UI` and `FitnessTracker.Core`,
  use `FitnessApp` as the root component, call `services.AddFitnessTrackerUI()`, and register native implementations of
  `IExerciseRepository`, `IWorkoutRepository` and `ISettingsRepository` (e.g. SQLite) plus `IFileSaver` (share sheet).
  The UI loads its CSS from `_content/FitnessTracker.UI/app.css`.
