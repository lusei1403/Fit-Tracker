using ApexCharts;
using FitnessTracker.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessTracker.UI.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers Core services and UI state. The host must also register implementations of
    /// IExerciseRepository, IWorkoutRepository, ISettingsRepository and IFileSaver.
    /// </summary>
    public static IServiceCollection AddFitnessTrackerUI(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ExerciseService>();
        services.AddScoped<WorkoutService>();
        services.AddScoped<BackupService>();
        services.AddScoped<AppState>();
        services.AddApexCharts();
        return services;
    }
}
