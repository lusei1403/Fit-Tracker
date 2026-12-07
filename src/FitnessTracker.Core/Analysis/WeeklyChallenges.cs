using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Icon">Icon name from the UI icon set.</param>
public sealed record Challenge(string Id, string Title, string Description, string Icon, decimal Value, decimal Target)
{
    public bool Done => Value >= Target;
    public double Progress => Target <= 0 ? 1 : Math.Clamp((double)(Value / Target), 0, 1);
}

/// <summary>
/// Three challenges per week, computed from the history (nothing is stored): the weekly workout target
/// plus two that rotate with the week number.
/// </summary>
public static class WeeklyChallenges
{
    private static readonly MuscleGroup[] Legs = [MuscleGroup.Quadriceps, MuscleGroup.Hamstrings, MuscleGroup.Glutes, MuscleGroup.Calves];
    private static readonly MuscleGroup[] Upper = [MuscleGroup.Chest, MuscleGroup.Back, MuscleGroup.Shoulders];

    /// <param name="workouts">All workouts (only completed ones count).</param>
    /// <param name="recordEvents">Record events of the same workouts.</param>
    public static IReadOnlyList<Challenge> For(
        DateOnly anyDayOfWeek, IReadOnlyList<Workout> workouts, IReadOnlyDictionary<Guid, Exercise> exercises,
        IReadOnlyList<PersonalRecordEvent> recordEvents, AppSettings settings)
    {
        var start = DateHelpers.StartOfWeek(anyDayOfWeek);
        var end = start.AddDays(6);
        var week = workouts.Where(w => w.IsCompleted && w.Date >= start && w.Date <= end).ToList();
        var lastWeek = workouts.Where(w => w.IsCompleted && w.Date >= start.AddDays(-7) && w.Date < start).ToList();
        var rotation = start.DayNumber / 7;

        var sets = week.SelectMany(w => w.Exercises.SelectMany(e => e.Sets.Where(s => s.CountsForStats).Select(s => (e.ExerciseId, s)))).ToList();
        MuscleGroup? Muscle(Guid id) => exercises.TryGetValue(id, out var ex) ? ex.MuscleGroup : null;
        int SetsFor(MuscleGroup[] groups) => sets.Count(x => Muscle(x.ExerciseId) is { } m && groups.Contains(m));

        var target = Math.Max(1, settings.WeeklyWorkoutTarget);
        var list = new List<Challenge>
        {
            new("workouts", "Wochenziel", $"{target} Trainings diese Woche", "dumbbell", week.Count, target),
        };

        list.Add((rotation % 3) switch
        {
            0 => new("legs", "Beintag", "10 Arbeitssätze für die Beine", "flame", SetsFor(Legs), 10),
            1 => new("variety", "Rundum", "6 verschiedene Muskelgruppen trainieren", "body",
                sets.Select(x => Muscle(x.ExerciseId)).Where(m => m is not null && m != MuscleGroup.FullBody).Distinct().Count(), 6),
            _ => new("upper", "Oberkörper", "15 Sätze für Brust, Rücken und Schultern", "flame", SetsFor(Upper), 15),
        });

        list.Add(((rotation / 3) % 3) switch
        {
            0 => new("record", "Rekordjagd", "Stelle einen neuen Rekord auf", "trophy",
                recordEvents.Count(e => e.Set.Date >= start && e.Set.Date <= end), 1),
            1 => VolumeChallenge(week, lastWeek),
            _ => new("long", "Durchhalten", "Ein Training mit mindestens 60 Minuten", "clock",
                week.Select(w => (decimal)((w.CompletedAt ?? w.StartedAt) - w.StartedAt).TotalMinutes).DefaultIfEmpty(0).Max(), 60),
        });
        return list;
    }

    private static Challenge VolumeChallenge(List<Workout> week, List<Workout> lastWeek)
    {
        static decimal Volume(IEnumerable<Workout> ws) => ws.SelectMany(w => w.AllSets).Where(s => s.CountsForStats).Sum(s => s.Volume);
        var previous = Volume(lastWeek);
        return new("volume", "Mehr als letzte Woche", "Bewege mehr Gesamtgewicht als in der Vorwoche", "chart",
            Math.Round(Volume(week)), Math.Max(1, Math.Round(previous) + 1));
    }
}
