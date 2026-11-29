using FitnessTracker.Core.Models;
using FitnessTracker.Core.Storage;
using FitnessTracker.Core.Validation;

namespace FitnessTracker.Core.Services;

public sealed record MetricPoint(DateOnly Date, decimal Value);

public class MeasurementService(IMeasurementRepository measurements)
{
    /// <summary>Newest first.</summary>
    public async Task<IReadOnlyList<BodyMeasurement>> GetAllAsync() =>
        (await measurements.GetAllAsync()).OrderByDescending(m => m.Date).ToList();

    public Task<BodyMeasurement?> GetAsync(Guid id) => measurements.GetAsync(id);

    public async Task SaveAsync(BodyMeasurement m)
    {
        var errors = MeasurementValidator.Validate(m);
        if (errors.Count > 0) throw new ValidationException(errors);
        await measurements.SaveAsync(m);
    }

    public Task DeleteAsync(Guid id) => measurements.DeleteAsync(id);

    /// <summary>One metric over time, oldest first, skipping days without that value.</summary>
    public static IReadOnlyList<MetricPoint> MetricSeries(
        IEnumerable<BodyMeasurement> all, Func<BodyMeasurement, decimal?> metric) =>
        all.Where(m => metric(m) is not null)
            .OrderBy(m => m.Date)
            .Select(m => new MetricPoint(m.Date, metric(m)!.Value))
            .ToList();
}
