using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Validation;
using FitnessTracker.Tests.Fakes;

namespace FitnessTracker.Tests.Services;

public class MeasurementServiceTests
{
    [Fact]
    public async Task Requires_at_least_one_value()
    {
        var app = new TestApp();
        await Assert.ThrowsAsync<ValidationException>(() =>
            app.MeasurementService.SaveAsync(new BodyMeasurement { Date = new DateOnly(2026, 11, 1) }));
    }

    [Theory]
    [InlineData(10.0,  null,  null)]
    [InlineData(500.0,  null,  null)]
    [InlineData(null, 1.0,  null)]
    [InlineData(null, 80.0,  null)]
    [InlineData(null,  null, 5.0)]
    [InlineData(null,  null, 400.0)]
    public async Task Rejects_out_of_range_values(double? weight, double? fat, double? waist)
    {
        var app = new TestApp();
        var m = new BodyMeasurement { Date = new DateOnly(2026, 11, 1), WeightKg = (decimal?)weight, BodyFatPercent = (decimal?)fat, WaistCm = (decimal?)waist };
        await Assert.ThrowsAsync<ValidationException>(() => app.MeasurementService.SaveAsync(m));
    }

    [Fact]
    public async Task Lists_newest_first_and_builds_series_oldest_first()
    {
        var app = new TestApp();
        await app.MeasurementService.SaveAsync(new BodyMeasurement { Date = new DateOnly(2026, 10, 1), WeightKg = 85 });
        await app.MeasurementService.SaveAsync(new BodyMeasurement { Date = new DateOnly(2026, 11, 1), WeightKg = 84, WaistCm = 90 });
        await app.MeasurementService.SaveAsync(new BodyMeasurement { Date = new DateOnly(2026, 10, 15), WaistCm = 91 });

        var all = await app.MeasurementService.GetAllAsync();
        Assert.Equal(new DateOnly(2026, 11, 1), all[0].Date);

        var weight = MeasurementService.MetricSeries(all, m => m.WeightKg);
        Assert.Equal([85m, 84m], weight.Select(p => p.Value));
        Assert.Equal(new DateOnly(2026, 10, 1), weight[0].Date);
    }

    [Fact]
    public async Task Delete_removes()
    {
        var app = new TestApp();
        var m = new BodyMeasurement { Date = new DateOnly(2026, 11, 1), WeightKg = 84 };
        await app.MeasurementService.SaveAsync(m);
        await app.MeasurementService.DeleteAsync(m.Id);
        Assert.Empty(await app.MeasurementService.GetAllAsync());
    }
}
