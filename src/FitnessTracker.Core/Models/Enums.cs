namespace FitnessTracker.Core.Models;

public enum MuscleGroup
{
    Chest,
    Back,
    Shoulders,
    Biceps,
    Triceps,
    Quadriceps,
    Hamstrings,
    Glutes,
    Calves,
    Core,
    FullBody,
}

public enum Equipment
{
    Barbell,
    Dumbbell,
    Machine,
    Cable,
    Bodyweight,
    Kettlebell,
    Other,
}

public enum SetType
{
    Working,
    Warmup,
    Drop,
}

public enum PlanMode
{
    /// <summary>Pick a plan (or an empty workout) each time.</summary>
    Flexible,

    /// <summary>Plans repeat in a fixed order; the next one is suggested.</summary>
    Rotation,
}

public enum WeightUnit
{
    Kg,
    Lb,
}

public enum ThemePreference
{
    System,
    Light,
    Dark,
}

/// <summary>Which strength standards the ranks compare against.</summary>
public enum RankStandard
{
    Men,
    Women,
}

/// <summary>Strength rank tiers, lowest first.</summary>
public enum RankTier
{
    Novice,
    Bronze,
    Silver,
    Gold,
    Platinum,
    Diamond,
    Elite,
}
