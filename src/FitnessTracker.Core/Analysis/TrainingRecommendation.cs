using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Analysis;

/// <param name="RecoveryPercent">Average recovery of the muscles the plan trains.</param>
public sealed record Recommendation(WorkoutTemplate Plan, int RecoveryPercent, IReadOnlyList<MuscleGroup> Muscles);

public static class TrainingRecommendation
{
    /// <summary>The plan whose muscles are best recovered right now (ties: first in the given order).</summary>
    public static Recommendation? Suggest(IEnumerable<WorkoutTemplate> plans, IReadOnlyList<MuscleRecoveryState> recovery, IEnumerable<Exercise> exercises)
    {
        var muscleOf = exercises.ToDictionary(e => e.Id, e => e.MuscleGroup);
        var percent = recovery.ToDictionary(r => r.Muscle, r => r.Percent);
        Recommendation? best = null;
        foreach (var plan in plans)
        {
            var muscles = plan.Exercises
                .Where(e => muscleOf.ContainsKey(e.ExerciseId))
                .SelectMany(e => muscleOf[e.ExerciseId] == MuscleGroup.FullBody ? MuscleRecovery.Muscles : [muscleOf[e.ExerciseId]])
                .Distinct().ToList();
            if (muscles.Count == 0) continue;
            var avg = (int)Math.Round(muscles.Average(m => percent.GetValueOrDefault(m, 100)));
            if (best is null || avg > best.RecoveryPercent) best = new Recommendation(plan, avg, muscles);
        }
        return best;
    }
}
