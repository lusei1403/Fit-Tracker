using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="Icon">Icon name from the UI icon set.</param>
/// <param name="Progress">0–1 toward the goal (1 when achieved).</param>
public sealed record Achievement(string Id, string Title, string Description, string Icon, bool Achieved, DateOnly? AchievedOn, double Progress);

/// <summary>Milestones computed from the training history (nothing is stored).</summary>
public static class Achievements
{
    private static readonly Guid BenchId = Guid.Parse("0b6f6a4e-0001-4000-8000-000000000001");
    private static readonly Guid SquatId = Guid.Parse("0b6f6a4e-0001-4000-8000-000000000004");
    private static readonly Guid DeadliftId = Guid.Parse("0b6f6a4e-0001-4000-8000-000000000007");

    public static IReadOnlyList<Achievement> Evaluate(IEnumerable<Workout> workouts, IEnumerable<Exercise> exercises)
    {
        var done = workouts.Where(w => w.IsCompleted).OrderBy(w => w.StartedAt).ToList();
        var list = new List<Achievement>();

        // Workout counts
        foreach (var (n, title) in new[] { (1, "Der Anfang"), (10, "Dranbleiben"), (50, "Gewohnheit"), (100, "Hundert"), (250, "Eisern") })
            list.Add(Threshold($"workouts-{n}", title, n == 1 ? "Erstes Training abgeschlossen" : $"{n} Trainings abgeschlossen", "dumbbell",
                n, done.Count, done.Count >= n ? done[n - 1].Date : null));

        // Best weekly streak
        var weeks = done.Select(w => DateHelpers.StartOfWeek(w.Date)).Distinct().OrderBy(d => d).ToList();
        var streakDates = new Dictionary<int, DateOnly>();
        int run = 0, best = 0;
        DateOnly? prev = null;
        foreach (var week in weeks)
        {
            run = prev is { } p && week == p.AddDays(7) ? run + 1 : 1;
            prev = week;
            best = Math.Max(best, run);
            if (!streakDates.ContainsKey(run))
                streakDates[run] = done.First(w => DateHelpers.StartOfWeek(w.Date) == week).Date;
        }
        foreach (var n in new[] { 4, 12, 26 })
            list.Add(Threshold($"streak-{n}", $"{n} Wochen am Stück", $"Mindestens ein Training pro Woche, {n} Wochen in Folge", "flame",
                n, best, streakDates.TryGetValue(n, out var d) ? d : null));

        // Lifetime volume
        decimal total = 0;
        var volumeDates = new Dictionary<int, DateOnly>();
        var tonnes = new[] { 10, 100, 1000 };
        foreach (var w in done)
        {
            total += w.AllSets.Where(s => s.CountsForStats).Sum(s => s.Volume);
            foreach (var t in tonnes) if (total >= t * 1000m && !volumeDates.ContainsKey(t)) volumeDates[t] = w.Date;
        }
        foreach (var t in tonnes)
            list.Add(Threshold($"volume-{t}t", $"{t} Tonnen", $"Insgesamt {t} t bewegt", "chart",
                t * 1000m, total, volumeDates.TryGetValue(t, out var d) ? d : null));

        // Records
        var index = Sessions.ByExercise(done);
        var records = PersonalRecordAnalyzer.GetRecordEvents(index).OrderBy(e => e.Set.Date).ToList();
        foreach (var n in new[] { 10, 50 })
            list.Add(Threshold($"records-{n}", $"{n} Rekorde", $"{n} persönliche Bestleistungen aufgestellt", "trophy",
                n, records.Count, records.Count >= n ? records[n - 1].Set.Date : null));

        // Strength clubs (heaviest single set)
        foreach (var (id, kg, title) in new[] { (BenchId, 100m, "100-kg-Bankdrücken"), (SquatId, 140m, "140-kg-Kniebeuge"), (DeadliftId, 180m, "180-kg-Kreuzheben") })
        {
            var sessions = index.GetValueOrDefault(id) ?? [];
            var heaviest = sessions.SelectMany(s => s.Sets).Select(s => s.WeightKg).DefaultIfEmpty(0).Max();
            var first = sessions.FirstOrDefault(s => s.Sets.Any(x => x.WeightKg >= kg));
            list.Add(Threshold($"club-{(id == BenchId ? "bench" : id == SquatId ? "squat" : "deadlift")}-{kg:0}", title, $"Mindestens {kg:0} kg in einem Satz", "trophy",
                kg, heaviest, first?.Date));
        }

        // Time of day
        var early = done.FirstOrDefault(w => w.StartedAt.Hour < 7);
        list.Add(new Achievement("early-bird", "Frühaufsteher", "Ein Training vor 7 Uhr begonnen", "calendar", early is not null, early?.Date, early is null ? 0 : 1));
        var late = done.FirstOrDefault(w => w.StartedAt.Hour >= 21);
        list.Add(new Achievement("night-owl", "Nachteule", "Ein Training ab 21 Uhr begonnen", "calendar", late is not null, late?.Date, late is null ? 0 : 1));

        return list;
    }

    private static Achievement Threshold(string id, string title, string description, string icon, decimal target, decimal value, DateOnly? on) =>
        new(id, title, description, icon, value >= target, value >= target ? on : null, target <= 0 ? 0 : Math.Min(1, (double)(value / target)));
}
