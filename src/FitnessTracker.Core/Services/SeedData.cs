using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Services;

public static class SeedData
{
    // Stable ids so a backup from one device merges cleanly with the seeded library on another.
    private static Exercise E(string id, string name, MuscleGroup m, Equipment e) =>
        new() { Id = Guid.Parse(id), Name = name, MuscleGroup = m, Equipment = e };

    public static IReadOnlyList<Exercise> Exercises { get; } =
    [
        E("0b6f6a4e-0001-4000-8000-000000000001", "Bench Press", MuscleGroup.Chest, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000002", "Incline Dumbbell Press", MuscleGroup.Chest, Equipment.Dumbbell),
        E("0b6f6a4e-0001-4000-8000-000000000003", "Dips", MuscleGroup.Chest, Equipment.Bodyweight),
        E("0b6f6a4e-0001-4000-8000-000000000004", "Squat", MuscleGroup.Quadriceps, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000005", "Leg Press", MuscleGroup.Quadriceps, Equipment.Machine),
        E("0b6f6a4e-0001-4000-8000-000000000006", "Bulgarian Split Squat", MuscleGroup.Quadriceps, Equipment.Dumbbell),
        E("0b6f6a4e-0001-4000-8000-000000000007", "Deadlift", MuscleGroup.Back, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000008", "Romanian Deadlift", MuscleGroup.Hamstrings, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000009", "Leg Curl", MuscleGroup.Hamstrings, Equipment.Machine),
        E("0b6f6a4e-0001-4000-8000-000000000010", "Hip Thrust", MuscleGroup.Glutes, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000011", "Overhead Press", MuscleGroup.Shoulders, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000012", "Lateral Raise", MuscleGroup.Shoulders, Equipment.Dumbbell),
        E("0b6f6a4e-0001-4000-8000-000000000013", "Barbell Row", MuscleGroup.Back, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000014", "Pull-Up", MuscleGroup.Back, Equipment.Bodyweight),
        E("0b6f6a4e-0001-4000-8000-000000000015", "Lat Pulldown", MuscleGroup.Back, Equipment.Cable),
        E("0b6f6a4e-0001-4000-8000-000000000016", "Seated Cable Row", MuscleGroup.Back, Equipment.Cable),
        E("0b6f6a4e-0001-4000-8000-000000000017", "Barbell Curl", MuscleGroup.Biceps, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000018", "Triceps Pushdown", MuscleGroup.Triceps, Equipment.Cable),
        E("0b6f6a4e-0001-4000-8000-000000000019", "Standing Calf Raise", MuscleGroup.Calves, Equipment.Machine),
        E("0b6f6a4e-0001-4000-8000-000000000020", "Plank", MuscleGroup.Core, Equipment.Bodyweight),
        E("0b6f6a4e-0001-4000-8000-000000000021", "Hanging Leg Raise", MuscleGroup.Core, Equipment.Bodyweight),
    ];
}
