using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;

namespace FitnessTracker.Core.Localization;

/// <summary>German display names for domain enums (the app is single-language German).</summary>
public static class GermanLabels
{
    public static string Of(MuscleGroup m) => m switch
    {
        MuscleGroup.Chest => "Brust",
        MuscleGroup.Back => "Rücken",
        MuscleGroup.Shoulders => "Schultern",
        MuscleGroup.Biceps => "Bizeps",
        MuscleGroup.Triceps => "Trizeps",
        MuscleGroup.Quadriceps => "Quadrizeps",
        MuscleGroup.Hamstrings => "Beinbeuger",
        MuscleGroup.Glutes => "Gesäß",
        MuscleGroup.Calves => "Waden",
        MuscleGroup.Core => "Rumpf",
        MuscleGroup.FullBody => "Ganzkörper",
        _ => m.ToString(),
    };

    public static string Of(Equipment e) => e switch
    {
        Equipment.Barbell => "Langhantel",
        Equipment.Dumbbell => "Kurzhantel",
        Equipment.Machine => "Maschine",
        Equipment.Cable => "Kabelzug",
        Equipment.Bodyweight => "Körpergewicht",
        Equipment.Kettlebell => "Kettlebell",
        Equipment.Other => "Sonstiges",
        _ => e.ToString(),
    };

    public static string Of(RecordType r) => r switch
    {
        RecordType.HeaviestWeight => "Schwerstes Gewicht",
        RecordType.BestEstimatedOneRepMax => "Bestes e1RM",
        RecordType.MostReps => "Meiste Wdh.",
        _ => r.ToString(),
    };

    public static string Of(BodyRegion r) => r switch
    {
        BodyRegion.Brust => "Brust",
        BodyRegion.Ruecken => "Rücken",
        BodyRegion.Schultern => "Schultern",
        BodyRegion.Arme => "Arme",
        BodyRegion.Beine => "Beine",
        BodyRegion.Rumpf => "Rumpf",
        _ => r.ToString(),
    };

    public static string Of(GoalType g) => g switch
    {
        GoalType.ExerciseOneRepMax => "e1RM einer Übung",
        GoalType.ExerciseHeaviest => "Gewicht einer Übung",
        GoalType.BodyWeight => "Körpergewicht",
        GoalType.WorkoutsPerWeek => "Trainings pro Woche",
        _ => g.ToString(),
    };

    public static string Of(SetType t) => t switch
    {
        SetType.Warmup => "Aufwärmsatz",
        SetType.Drop => "Dropsatz",
        _ => "Arbeitssatz",
    };

    public static string Of(RankTier t) => t switch
    {
        RankTier.Novice => "Neuling",
        RankTier.Bronze => "Bronze",
        RankTier.Silver => "Silber",
        RankTier.Gold => "Gold",
        RankTier.Platinum => "Platin",
        RankTier.Diamond => "Diamant",
        RankTier.Elite => "Elite",
        _ => t.ToString(),
    };
}
