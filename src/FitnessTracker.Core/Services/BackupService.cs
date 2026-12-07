using System.Text.Json;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Core.Services;

public sealed class BackupDocument
{
    /// <summary>2 added plans, goals and measurements. Version 1 files still import.</summary>
    public const int CurrentFormatVersion = 2;

    public const string AppId = "FitnessTracker";

    /// <summary>Must be present in the file; guards against importing unrelated JSON.</summary>
    public string? App { get; set; }
    public int FormatVersion { get; set; } = CurrentFormatVersion;
    public DateTime ExportedAt { get; set; }
    public List<Exercise> Exercises { get; set; } = new();
    public List<Workout> Workouts { get; set; } = new();
    public List<WorkoutTemplate> Templates { get; set; } = new();
    public List<Goal> Goals { get; set; } = new();
    public List<BodyMeasurement> Measurements { get; set; } = new();
    public AppSettings? Settings { get; set; }
}

public enum ImportMode
{
    /// <summary>Delete everything on this device, then load the backup.</summary>
    Replace,

    /// <summary>Add or overwrite items by id; keep everything else.</summary>
    Merge,
}

public sealed record ImportResult(int Exercises, int Workouts);

public class BackupService(
    IExerciseRepository exercises,
    IWorkoutRepository workouts,
    ISettingsRepository settings,
    ITemplateRepository templates,
    IGoalRepository goals,
    IMeasurementRepository measurements,
    TimeProvider time)
{
    /// <summary>Guards against files that would freeze the app or fill the browser storage.</summary>
    public const int MaxImportBytes = 20_000_000;
    public const int MaxWorkouts = 20_000;
    public const int MaxExercises = 2_000;
    public const int MaxTemplates = 500;
    public const int MaxGoals = 500;
    public const int MaxMeasurements = 20_000;

    public async Task<string> ExportAsync()
    {
        var doc = new BackupDocument
        {
            App = BackupDocument.AppId,
            ExportedAt = time.GetLocalNow().DateTime,
            Exercises = (await exercises.GetAllAsync()).ToList(),
            Workouts = (await workouts.GetAllAsync()).OrderBy(w => w.StartedAt).ToList(),
            Templates = (await templates.GetAllAsync()).ToList(),
            Goals = (await goals.GetAllAsync()).ToList(),
            Measurements = (await measurements.GetAllAsync()).OrderBy(m => m.Date).ToList(),
            Settings = await settings.GetAsync(),
        };
        return JsonSerializer.Serialize(doc, JsonDefaults.Options);
    }

    public string SuggestedFileName() => $"fitness-backup-{time.GetLocalNow():yyyy-MM-dd}.json";

    /// <summary>Parses and validates a backup without changing anything.</summary>
    public static BackupDocument Parse(string json)
    {
        if (json.Length > MaxImportBytes)
            throw new ValidationException($"Die Datei ist zu groß (max. {MaxImportBytes / 1_000_000} MB).");

        BackupDocument? doc;
        try
        {
            doc = JsonSerializer.Deserialize<BackupDocument>(json, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new ValidationException($"Die Datei ist kein gültiges Backup: {ex.Message}");
        }

        if (doc is null || doc.App != BackupDocument.AppId)
            throw new ValidationException("Die Datei ist kein Fit-Tracker-Backup.");
        if (doc.FormatVersion > BackupDocument.CurrentFormatVersion)
            throw new ValidationException("Dieses Backup stammt von einer neueren App-Version.");

        doc.Exercises ??= new();
        doc.Workouts ??= new();
        doc.Templates ??= new();
        doc.Goals ??= new();
        doc.Measurements ??= new();

        var errors = new List<string>();
        void Limit(int count, int max, string what)
        {
            if (count > max) errors.Add($"Zu viele {what} in der Datei ({count}, max. {max}).");
        }
        Limit(doc.Workouts.Count, MaxWorkouts, "Trainings");
        Limit(doc.Exercises.Count, MaxExercises, "Übungen");
        Limit(doc.Templates.Count, MaxTemplates, "Pläne");
        Limit(doc.Goals.Count, MaxGoals, "Ziele");
        Limit(doc.Measurements.Count, MaxMeasurements, "Messungen");
        if (errors.Count > 0) throw new ValidationException(errors);

        void NoDuplicates<T>(IEnumerable<T> items, Func<T, Guid> id, string what)
        {
            if (items.GroupBy(id).Any(g => g.Count() > 1)) errors.Add($"Doppelte IDs im Backup ({what}).");
        }
        NoDuplicates(doc.Exercises, e => e.Id, "Übungen");
        NoDuplicates(doc.Workouts, w => w.Id, "Trainings");
        NoDuplicates(doc.Templates, t => t.Id, "Pläne");
        NoDuplicates(doc.Goals, g => g.Id, "Ziele");
        NoDuplicates(doc.Measurements, m => m.Id, "Messungen");

        foreach (var e in doc.Exercises)
            errors.AddRange(ExerciseValidator.Validate(e, doc.Exercises).Select(m => $"Übung „{e.Name}“: {m}"));

        var knownExercises = doc.Exercises.Select(e => e.Id).ToHashSet();
        foreach (var w in doc.Workouts)
        {
            w.Exercises ??= new();
            foreach (var we in w.Exercises) we.Sets ??= new();
            var label = $"Training vom {w.StartedAt:dd.MM.yyyy}";
            errors.AddRange(WorkoutValidator.Validate(w).Select(m => $"{label}: {m}"));
            if (w.Exercises.Any(we => !knownExercises.Contains(we.ExerciseId)))
                errors.Add($"{label}: verweist auf eine Übung, die nicht im Backup ist.");
        }

        foreach (var t in doc.Templates)
        {
            t.Exercises ??= new();
            errors.AddRange(TemplateValidator.Validate(t, doc.Templates, knownExercises).Select(m => $"Plan „{t.Name}“: {m}"));
        }
        foreach (var g in doc.Goals)
            errors.AddRange(GoalValidator.Validate(g, knownExercises).Select(m => $"Ziel: {m}"));
        foreach (var m in doc.Measurements)
            errors.AddRange(MeasurementValidator.Validate(m).Select(e => $"Messung vom {m.Date:dd.MM.yyyy}: {e}"));
        if (doc.Settings is { } s)
        {
            if (s.DefaultRestSeconds is < 0 or > TemplateValidator.MaxRestSeconds) errors.Add("Einstellungen: ungültige Pausenzeit.");
            if (s.BarWeightKg is < 0 or > 100) errors.Add("Einstellungen: ungültiges Stangengewicht.");
            if (s.WeeklyWorkoutTarget is < 0 or > 14 || s.WeeklySetTarget is < 0 or > 500 || s.WeeklyMinuteTarget is < 0 or > 3000)
                errors.Add("Einstellungen: ungültige Wochenziele.");
            if (!Enum.IsDefined(s.RankStandard)) errors.Add("Einstellungen: ungültige Vergleichsgruppe.");
            s.RotationOrder ??= new();
        }

        if (errors.Count > 0) throw new ValidationException(errors.Distinct().Take(20));
        return doc;
    }

    public async Task<ImportResult> ImportAsync(string json, ImportMode mode)
    {
        var doc = Parse(json);

        if (mode == ImportMode.Replace)
        {
            await exercises.ReplaceAllAsync(doc.Exercises);
            await workouts.ReplaceAllAsync(doc.Workouts);
            await templates.ReplaceAllAsync(doc.Templates);
            await goals.ReplaceAllAsync(doc.Goals);
            await measurements.ReplaceAllAsync(doc.Measurements);
        }
        else
        {
            // Merge exercises by id, and avoid duplicate names by mapping same-named exercises onto the local one.
            var local = (await exercises.GetAllAsync()).ToList();
            var idMap = new Dictionary<Guid, Guid>();
            foreach (var e in doc.Exercises)
            {
                var sameName = local.FirstOrDefault(l => l.Id != e.Id
                    && string.Equals(l.Name.Trim(), e.Name.Trim(), StringComparison.OrdinalIgnoreCase));
                if (sameName is not null && local.All(l => l.Id != e.Id))
                {
                    idMap[e.Id] = sameName.Id;
                    continue;
                }
                await exercises.SaveAsync(e);
                local.RemoveAll(l => l.Id == e.Id);
                local.Add(e);
            }
            Guid Map(Guid id) => idMap.TryGetValue(id, out var mapped) ? mapped : id;

            foreach (var w in doc.Workouts)
            {
                foreach (var we in w.Exercises) we.ExerciseId = Map(we.ExerciseId);
                await workouts.SaveAsync(w);
            }
            foreach (var t in doc.Templates)
            {
                foreach (var te in t.Exercises) te.ExerciseId = Map(te.ExerciseId);
                await templates.SaveAsync(t);
            }
            foreach (var g in doc.Goals)
            {
                if (g.ExerciseId is { } id) g.ExerciseId = Map(id);
                await goals.SaveAsync(g);
            }
            foreach (var m in doc.Measurements) await measurements.SaveAsync(m);
        }

        var current = await settings.GetAsync();
        if (doc.Settings is { } imported)
        {
            current.Unit = imported.Unit;
            current.Theme = imported.Theme;
            if (doc.FormatVersion >= 2)
            {
                current.PlanMode = imported.PlanMode;
                current.DefaultRestSeconds = imported.DefaultRestSeconds;
                current.BarWeightKg = imported.BarWeightKg;
                current.WeeklyWorkoutTarget = imported.WeeklyWorkoutTarget;
                current.WeeklySetTarget = imported.WeeklySetTarget;
                current.WeeklyMinuteTarget = imported.WeeklyMinuteTarget;
                current.RankStandard = imported.RankStandard;
                current.RotationOrder = mode == ImportMode.Replace
                    ? imported.RotationOrder.ToList()
                    : current.RotationOrder.Concat(imported.RotationOrder).Distinct().ToList();
            }
        }
        current.ExercisesSeeded = true; // never re-seed over imported data
        await settings.SaveAsync(current);

        return new ImportResult(doc.Exercises.Count, doc.Workouts.Count);
    }
}
