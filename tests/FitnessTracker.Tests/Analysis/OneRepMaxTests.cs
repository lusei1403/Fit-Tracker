using FitnessTracker.Core.Analysis;

namespace FitnessTracker.Tests.Analysis;

public class OneRepMaxTests
{
    [Theory]
    [InlineData(100, 1, 100)]
    [InlineData(100, 10, 133.333333)]
    [InlineData(100, 5, 116.666667)]
    [InlineData(60, 30, 120)]
    public void Epley_matches_formula(decimal weight, int reps, decimal expected)
    {
        Assert.Equal(expected, Math.Round(OneRepMax.Epley(weight, reps), 6));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-10, 5)]
    [InlineData(100, 0)]
    [InlineData(100, -1)]
    public void Epley_is_zero_for_non_positive_input(decimal weight, int reps)
    {
        Assert.Equal(0m, OneRepMax.Epley(weight, reps));
    }

    [Fact]
    public void Epley_increases_with_reps_and_weight()
    {
        Assert.True(OneRepMax.Epley(100, 6) > OneRepMax.Epley(100, 5));
        Assert.True(OneRepMax.Epley(102.5m, 5) > OneRepMax.Epley(100, 5));
    }
}

public class DateHelpersTests
{
    [Theory]
    [InlineData(2026, 11, 23, 2026, 11, 23)] // Monday
    [InlineData(2026, 11, 26, 2026, 11, 23)] // Thursday
    [InlineData(2026, 11, 29, 2026, 11, 23)] // Sunday
    [InlineData(2027, 1, 1, 2026, 12, 28)]   // across the new year
    public void StartOfWeek_is_monday(int y, int m, int d, int ey, int em, int ed)
    {
        Assert.Equal(new DateOnly(ey, em, ed), DateHelpers.StartOfWeek(new DateOnly(y, m, d)));
    }
}
