using FitnessTracker.Core.Models;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Tests.Validation;

public class SetValidatorTests
{
    [Theory]
    [InlineData(0, 1, null)]
    [InlineData(100, 5, null)]
    [InlineData(100, 5, 8.0)]
    [InlineData(100, 5, 7.5)]
    [InlineData(1000, 1000, 10.0)]
    public void Valid_sets_have_no_errors(decimal weight, int reps, double? rpe)
    {
        Assert.Empty(SetValidator.Validate(weight, reps, (decimal?)rpe));
    }

    [Theory]
    [InlineData(-0.5, 5, null, "negativ")]
    [InlineData(1000.5, 5, null, "höchstens")]
    [InlineData(50, 0, null, "Mindestens 1")]
    [InlineData(50, -3, null, "Mindestens 1")]
    [InlineData(50, 1001, null, "höchstens")]
    [InlineData(50, 5, 0.5, "zwischen 1 und 10")]
    [InlineData(50, 5, 11.0, "zwischen 1 und 10")]
    [InlineData(50, 5, 7.3, "0,5")]
    public void Invalid_sets_report_errors(decimal weight, int reps, double? rpe, string expected)
    {
        var errors = SetValidator.Validate(weight, reps, (decimal?)rpe);
        Assert.Contains(errors, e => e.Contains(expected));
    }

    [Fact]
    public void EnsureValid_throws_with_all_errors()
    {
        var ex = Assert.Throws<ValidationException>(() =>
            SetValidator.EnsureValid(new SetEntry { WeightKg = -1, Reps = 0 }));
        Assert.Equal(2, ex.Errors.Count);
    }
}

public class ExerciseValidatorTests
{
    private static readonly Exercise Bench = new() { Name = "Bench Press" };

    [Fact]
    public void Requires_name()
    {
        var errors = ExerciseValidator.Validate(new Exercise { Name = "   " }, []);
        Assert.Contains("Name fehlt.", errors);
    }

    [Fact]
    public void Rejects_duplicate_name_case_insensitive()
    {
        var errors = ExerciseValidator.Validate(new Exercise { Name = " bench press " }, [Bench]);
        Assert.Single(errors);
    }

    [Fact]
    public void Allows_same_name_for_same_exercise_when_editing()
    {
        var edited = new Exercise { Id = Bench.Id, Name = "Bench Press" };
        Assert.Empty(ExerciseValidator.Validate(edited, [Bench]));
    }

    [Fact]
    public void Rejects_too_long_name()
    {
        var errors = ExerciseValidator.Validate(new Exercise { Name = new string('x', 81) }, []);
        Assert.Single(errors);
    }

    [Fact]
    public void Rejects_undefined_enum_values()
    {
        var errors = ExerciseValidator.Validate(
            new Exercise { Name = "X", MuscleGroup = (MuscleGroup)99, Equipment = (Equipment)99 }, []);
        Assert.Equal(2, errors.Count);
    }
}

public class WorkoutValidatorTests
{
    [Fact]
    public void Rejects_end_before_start_and_invalid_sets()
    {
        var w = new Workout
        {
            StartedAt = new DateTime(2026, 1, 10, 10, 0, 0),
            CompletedAt = new DateTime(2026, 1, 10, 9, 0, 0),
            Exercises = [new WorkoutExercise { Sets = [new SetEntry { WeightKg = -5, Reps = 5 }] }],
        };
        var errors = WorkoutValidator.Validate(w);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void Valid_workout_passes()
    {
        var w = new Workout
        {
            StartedAt = new DateTime(2026, 1, 10, 10, 0, 0),
            CompletedAt = new DateTime(2026, 1, 10, 11, 0, 0),
            Exercises = [new WorkoutExercise { Sets = [new SetEntry { WeightKg = 60, Reps = 5 }] }],
        };
        Assert.Empty(WorkoutValidator.Validate(w));
    }
}

public class UnitConverterTests
{
    [Fact]
    public void Kg_is_identity() => Assert.Equal(100m, UnitConverter.ToKg(100m, WeightUnit.Kg));

    [Theory]
    [InlineData(225)]
    [InlineData(135)]
    [InlineData(2.5)]
    [InlineData(45)]
    public void Pounds_round_trip_to_one_decimal(decimal lb)
    {
        var kg = UnitConverter.ToKg(lb, WeightUnit.Lb);
        Assert.Equal(lb, UnitConverter.Display(kg, WeightUnit.Lb));
    }
}
