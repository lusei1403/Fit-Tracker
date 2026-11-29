using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Services;

public static class SeedData
{
    // Stable ids so a backup from one device merges cleanly with the seeded library on another.
    private static Exercise E(string id, string name, MuscleGroup m, Equipment e) =>
        new() { Id = Guid.Parse(id), Name = name, MuscleGroup = m, Equipment = e };

    public static IReadOnlyList<Exercise> Exercises { get; } =
    [
        E("0b6f6a4e-0001-4000-8000-000000000001", "Bankdrücken", MuscleGroup.Chest, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000002", "Schrägbankdrücken KH", MuscleGroup.Chest, Equipment.Dumbbell),
        E("0b6f6a4e-0001-4000-8000-000000000003", "Dips", MuscleGroup.Chest, Equipment.Bodyweight),
        E("0b6f6a4e-0001-4000-8000-000000000004", "Kniebeuge", MuscleGroup.Quadriceps, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000005", "Beinpresse", MuscleGroup.Quadriceps, Equipment.Machine),
        E("0b6f6a4e-0001-4000-8000-000000000006", "Bulgarian Split Squat", MuscleGroup.Quadriceps, Equipment.Dumbbell),
        E("0b6f6a4e-0001-4000-8000-000000000007", "Kreuzheben", MuscleGroup.Back, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000008", "Rumänisches Kreuzheben", MuscleGroup.Hamstrings, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000009", "Beincurl", MuscleGroup.Hamstrings, Equipment.Machine),
        E("0b6f6a4e-0001-4000-8000-000000000010", "Hip Thrust", MuscleGroup.Glutes, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000011", "Schulterdrücken", MuscleGroup.Shoulders, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000012", "Seitheben", MuscleGroup.Shoulders, Equipment.Dumbbell),
        E("0b6f6a4e-0001-4000-8000-000000000013", "Langhantelrudern", MuscleGroup.Back, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000014", "Klimmzug", MuscleGroup.Back, Equipment.Bodyweight),
        E("0b6f6a4e-0001-4000-8000-000000000015", "Latzug", MuscleGroup.Back, Equipment.Cable),
        E("0b6f6a4e-0001-4000-8000-000000000016", "Rudern am Kabel", MuscleGroup.Back, Equipment.Cable),
        E("0b6f6a4e-0001-4000-8000-000000000017", "Langhantel-Curl", MuscleGroup.Biceps, Equipment.Barbell),
        E("0b6f6a4e-0001-4000-8000-000000000018", "Trizepsdrücken am Kabel", MuscleGroup.Triceps, Equipment.Cable),
        E("0b6f6a4e-0001-4000-8000-000000000019", "Wadenheben stehend", MuscleGroup.Calves, Equipment.Machine),
        E("0b6f6a4e-0001-4000-8000-000000000020", "Unterarmstütz", MuscleGroup.Core, Equipment.Bodyweight),
        E("0b6f6a4e-0001-4000-8000-000000000021", "Beinheben hängend", MuscleGroup.Core, Equipment.Bodyweight),
    ];

    /// <summary>English names the library was seeded with before the UI became German (by id).</summary>
    public static IReadOnlyDictionary<Guid, string> LegacyEnglishNames { get; } = new Dictionary<Guid, string>
    {
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000001")] = "Bench Press",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000002")] = "Incline Dumbbell Press",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000003")] = "Dips",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000004")] = "Squat",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000005")] = "Leg Press",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000006")] = "Bulgarian Split Squat",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000007")] = "Deadlift",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000008")] = "Romanian Deadlift",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000009")] = "Leg Curl",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000010")] = "Hip Thrust",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000011")] = "Overhead Press",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000012")] = "Lateral Raise",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000013")] = "Barbell Row",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000014")] = "Pull-Up",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000015")] = "Lat Pulldown",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000016")] = "Seated Cable Row",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000017")] = "Barbell Curl",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000018")] = "Triceps Pushdown",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000019")] = "Standing Calf Raise",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000020")] = "Plank",
        [Guid.Parse("0b6f6a4e-0001-4000-8000-000000000021")] = "Hanging Leg Raise",
    };
}
