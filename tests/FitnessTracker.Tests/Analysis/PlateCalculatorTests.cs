using FitnessTracker.Core.Analysis;
using FitnessTracker.Core.Models;

namespace FitnessTracker.Tests.Analysis;

public class PlateCalculatorTests
{
    [Theory]
    [InlineData(100, "25,15")]
    [InlineData(82.5, "25,5,1.25")]
    [InlineData(140, "25,25,10")]
    [InlineData(22.5, "1.25")]
    public void Loads_exact_weights_in_kg(decimal total, string expected)
    {
        var load = PlateCalculator.Calculate(total, 20m, WeightUnit.Kg);
        Assert.Equal(expected, string.Join(",", load.PerSide.Select(p => p.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        Assert.Equal(0m, load.Remainder);
        Assert.False(load.BelowBar);
    }

    [Fact]
    public void Bar_only_needs_no_plates()
    {
        var load = PlateCalculator.Calculate(20m, 20m, WeightUnit.Kg);
        Assert.Empty(load.PerSide);
        Assert.False(load.BelowBar);
        Assert.Equal(0m, load.Remainder);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(0)]
    public void Below_bar_is_flagged(decimal total)
    {
        var load = PlateCalculator.Calculate(total, 20m, WeightUnit.Kg);
        Assert.True(load.BelowBar);
        Assert.Empty(load.PerSide);
    }

    [Fact]
    public void Unloadable_weight_reports_remainder()
    {
        var load = PlateCalculator.Calculate(81m, 20m, WeightUnit.Kg);
        Assert.Equal([25m, 5m], load.PerSide);
        Assert.Equal(1m, load.Remainder);
    }

    [Fact]
    public void Pounds_use_pound_plates()
    {
        var load = PlateCalculator.Calculate(225m, 45m, WeightUnit.Lb);
        Assert.Equal([45m, 45m], load.PerSide);
        Assert.Equal(0m, load.Remainder);
    }
}
