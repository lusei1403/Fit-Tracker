using ApexCharts;
using FitnessTracker.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessTracker.UI.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers Core services and UI state. The host must also register implementations of
    /// IExerciseRepository, IWorkoutRepository, ISettingsRepository, ITemplateRepository,
    /// IGoalRepository, IMeasurementRepository and IFileSaver.
    /// </summary>
    public static IServiceCollection AddFitnessTrackerUI(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ExerciseService>();
        services.AddScoped<WorkoutService>();
        services.AddScoped<BackupService>();
        services.AddScoped<TemplateService>();
        services.AddScoped<GoalService>();
        services.AddScoped<MeasurementService>();
        services.AddScoped<RestTimer>();
        services.AddScoped<UiInterop>();
        services.AddScoped<AppState>();
        services.AddApexCharts();
        return services;
    }
}
