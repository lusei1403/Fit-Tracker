using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Localization;
using FitnessTracker.Core.Models;

namespace FitnessTracker.Tests.Localization;

public class GermanLabelsTests
{
    [Theory]
    [InlineData(MuscleGroup.Chest, "Brust")]
    [InlineData(MuscleGroup.Back, "Rücken")]
    [InlineData(MuscleGroup.Shoulders, "Schultern")]
    [InlineData(MuscleGroup.Biceps, "Bizeps")]
    [InlineData(MuscleGroup.Triceps, "Trizeps")]
    [InlineData(MuscleGroup.Quadriceps, "Quadrizeps")]
    [InlineData(MuscleGroup.Hamstrings, "Beinbeuger")]
    [InlineData(MuscleGroup.Glutes, "Gesäß")]
    [InlineData(MuscleGroup.Calves, "Waden")]
    [InlineData(MuscleGroup.Core, "Rumpf")]
    [InlineData(MuscleGroup.FullBody, "Ganzkörper")]
    public void Muscle_groups(MuscleGroup m, string expected) => Assert.Equal(expected, GermanLabels.Of(m));

    [Theory]
    [InlineData(Equipment.Barbell, "Langhantel")]
    [InlineData(Equipment.Dumbbell, "Kurzhantel")]
    [InlineData(Equipment.Machine, "Maschine")]
    [InlineData(Equipment.Cable, "Kabelzug")]
    [InlineData(Equipment.Bodyweight, "Körpergewicht")]
    [InlineData(Equipment.Kettlebell, "Kettlebell")]
    [InlineData(Equipment.Other, "Sonstiges")]
    public void Equipment_labels(Equipment e, string expected) => Assert.Equal(expected, GermanLabels.Of(e));

    [Fact]
    public void Every_enum_value_has_a_label()
    {
        Assert.All(Enum.GetValues<MuscleGroup>(), m => Assert.False(string.IsNullOrEmpty(GermanLabels.Of(m))));
        Assert.All(Enum.GetValues<Equipment>(), e => Assert.False(string.IsNullOrEmpty(GermanLabels.Of(e))));
        Assert.All(Enum.GetValues<RecordType>(), r => Assert.False(string.IsNullOrEmpty(GermanLabels.Of(r))));
        Assert.All(Enum.GetValues<BodyRegion>(), r => Assert.False(string.IsNullOrEmpty(GermanLabels.Of(r))));
        Assert.All(Enum.GetValues<GoalType>(), g => Assert.False(string.IsNullOrEmpty(GermanLabels.Of(g))));
    }

    [Fact]
    public void Regions_and_records()
    {
        Assert.Equal("Rücken", GermanLabels.Of(BodyRegion.Ruecken));
        Assert.Equal("Schwerstes Gewicht", GermanLabels.Of(RecordType.HeaviestWeight));
        Assert.Equal("Bestes e1RM", GermanLabels.Of(RecordType.BestEstimatedOneRepMax));
        Assert.Equal("Meiste Wdh.", GermanLabels.Of(RecordType.MostReps));
    }

    [Fact]
    public void Seeded_exercise_names_are_german()
    {
        Assert.Contains(Core.Services.SeedData.Exercises, e => e.Name == "Bankdrücken");
        Assert.Contains(Core.Services.SeedData.Exercises, e => e.Name == "Kniebeuge");
        Assert.Contains(Core.Services.SeedData.Exercises, e => e.Name == "Kreuzheben");
    }
}
