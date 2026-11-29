using System.Text.Json;
using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Core.Services;

public sealed class BackupDocument
{
    public const int CurrentFormatVersion = 1;

    public const string AppId = "FitnessTracker";

    /// <summary>Must be present in the file; guards against importing unrelated JSON.</summary>
    public string? App { get; set; }
    public int FormatVersion { get; set; } = CurrentFormatVersion;
    public DateTime ExportedAt { get; set; }
    public List<Exercise> Exercises { get; set; } = new();
    public List<Workout> Workouts { get; set; } = new();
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
    IExerciseRepository exercises, IWorkoutRepository workouts, ISettingsRepository settings, TimeProvider time)
{
    public async Task<string> ExportAsync()
    {
        var doc = new BackupDocument
        {
            App = BackupDocument.AppId,
            ExportedAt = time.GetLocalNow().DateTime,
            Exercises = (await exercises.GetAllAsync()).ToList(),
            Workouts = (await workouts.GetAllAsync()).OrderBy(w => w.StartedAt).ToList(),
            Settings = await settings.GetAsync(),
        };
        return JsonSerializer.Serialize(doc, JsonDefaults.Options);
    }

    public string SuggestedFileName() => $"fitness-backup-{time.GetLocalNow():yyyy-MM-dd}.json";

    /// <summary>Parses and validates a backup without changing anything.</summary>
    public static BackupDocument Parse(string json)
    {
        BackupDocument? doc;
        try
        {
            doc = JsonSerializer.Deserialize<BackupDocument>(json, JsonDefaults.Options);
        }
        catch (JsonException ex)
        {
            throw new ValidationException($"The file is not a valid backup: {ex.Message}");
        }

        if (doc is null || doc.App != BackupDocument.AppId)
            throw new ValidationException("The file is not a FitnessTracker backup.");
        if (doc.FormatVersion > BackupDocument.CurrentFormatVersion)
            throw new ValidationException("This backup was made by a newer version of the app.");

        var errors = new List<string>();
        doc.Exercises ??= new();
        doc.Workouts ??= new();

        if (doc.Exercises.GroupBy(e => e.Id).Any(g => g.Count() > 1)) errors.Add("Backup contains duplicate exercise ids.");
        if (doc.Workouts.GroupBy(w => w.Id).Any(g => g.Count() > 1)) errors.Add("Backup contains duplicate workout ids.");

        foreach (var e in doc.Exercises)
            errors.AddRange(ExerciseValidator.Validate(e, doc.Exercises).Select(m => $"Exercise \"{e.Name}\": {m}"));

        var knownExercises = doc.Exercises.Select(e => e.Id).ToHashSet();
        foreach (var w in doc.Workouts)
        {
            w.Exercises ??= new();
            foreach (var we in w.Exercises) we.Sets ??= new();
            var label = $"Workout {w.StartedAt:yyyy-MM-dd}";
            errors.AddRange(WorkoutValidator.Validate(w).Select(m => $"{label}: {m}"));
            if (w.Exercises.Any(we => !knownExercises.Contains(we.ExerciseId)))
                errors.Add($"{label}: references an exercise that is not in the backup.");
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
            foreach (var w in doc.Workouts)
            {
                foreach (var we in w.Exercises)
                    if (idMap.TryGetValue(we.ExerciseId, out var mapped)) we.ExerciseId = mapped;
                await workouts.SaveAsync(w);
            }
        }

        var s = await settings.GetAsync();
        if (doc.Settings is not null)
        {
            s.Unit = doc.Settings.Unit;
            s.Theme = doc.Settings.Theme;
        }
        s.ExercisesSeeded = true; // never re-seed over imported data
        await settings.SaveAsync(s);

        return new ImportResult(doc.Exercises.Count, doc.Workouts.Count);
    }
}
