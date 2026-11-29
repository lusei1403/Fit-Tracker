using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <summary>Coarse body regions for the weekly overview (German names match the UI).</summary>
public enum BodyRegion
{
    Brust,
    Ruecken,
    Schultern,
    Arme,
    Beine,
    Rumpf,
}

/// <param name="Sets">Completed working/drop sets this week.</param>
/// <param name="TooLow">Clearly below the usual load (see <see cref="MuscleOverview.ForWeek"/>).</param>
public sealed record RegionLoad(BodyRegion Region, int Sets, decimal PreviousFourWeekAverage, bool TooLow);

public static class MuscleOverview
{
    private static readonly BodyRegion[] AllRegions = Enum.GetValues<BodyRegion>();

    public static IReadOnlyList<BodyRegion> RegionsOf(MuscleGroup group) => group switch
    {
        MuscleGroup.Chest => [BodyRegion.Brust],
        MuscleGroup.Back => [BodyRegion.Ruecken],
        MuscleGroup.Shoulders => [BodyRegion.Schultern],
        MuscleGroup.Biceps or MuscleGroup.Triceps => [BodyRegion.Arme],
        MuscleGroup.Quadriceps or MuscleGroup.Hamstrings or MuscleGroup.Glutes or MuscleGroup.Calves => [BodyRegion.Beine],
        MuscleGroup.Core => [BodyRegion.Rumpf],
        MuscleGroup.FullBody => AllRegions,
        _ => [],
    };

    /// <summary>
    /// Sets per region in the week of <paramref name="today"/>, compared with the average of the
    /// four weeks before. A region is flagged too low from Thursday on, when its average is at
    /// least 4 sets and this week is below 40 % of it.
    /// </summary>
    public static IReadOnlyList<RegionLoad> ForWeek(IEnumerable<Workout> workouts, IEnumerable<Exercise> exercises, DateOnly today)
    {
        var muscleOf = exercises.ToDictionary(e => e.Id, e => e.MuscleGroup);
        var thisWeek = DateHelpers.StartOfWeek(today);
        var firstWeek = thisWeek.AddDays(-28);
        var counts = new Dictionary<(DateOnly Week, BodyRegion Region), int>();

        foreach (var w in workouts.Where(w => w.IsCompleted))
        {
            var week = DateHelpers.StartOfWeek(w.Date);
            if (week < firstWeek || week > thisWeek) continue;
            foreach (var we in w.Exercises)
            {
                if (!muscleOf.TryGetValue(we.ExerciseId, out var muscle)) continue;
                var sets = we.Sets.Count(s => s.CountsForStats);
                if (sets == 0) continue;
                foreach (var region in RegionsOf(muscle))
                    counts[(week, region)] = counts.GetValueOrDefault((week, region)) + sets;
            }
        }

        var lateInWeek = today.DayOfWeek is DayOfWeek.Thursday or DayOfWeek.Friday or DayOfWeek.Saturday or DayOfWeek.Sunday;
        return AllRegions.Select(region =>
        {
            var current = counts.GetValueOrDefault((thisWeek, region));
            var average = Enumerable.Range(1, 4).Sum(i => counts.GetValueOrDefault((thisWeek.AddDays(-7 * i), region))) / 4m;
            var tooLow = lateInWeek && average >= 4 && current < 0.4m * average;
            return new RegionLoad(region, current, average, tooLow);
        }).ToList();
    }
}
