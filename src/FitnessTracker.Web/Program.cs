using System.Globalization;
using FitnessTracker.Core.Storage;
using FitnessTracker.UI;
using FitnessTracker.UI.Services;
using FitnessTracker.Web.Storage;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<FitnessApp>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Browser-specific implementations of the Core/UI abstractions.
builder.Services.AddScoped<IExerciseRepository, IndexedDbExerciseRepository>();
builder.Services.AddScoped<IWorkoutRepository, IndexedDbWorkoutRepository>();
builder.Services.AddScoped<ISettingsRepository, IndexedDbSettingsRepository>();
builder.Services.AddScoped<ITemplateRepository, IndexedDbTemplateRepository>();
builder.Services.AddScoped<IGoalRepository, IndexedDbGoalRepository>();
builder.Services.AddScoped<IMeasurementRepository, IndexedDbMeasurementRepository>();
builder.Services.AddScoped<IFileSaver, BrowserFileSaver>();

builder.Services.AddFitnessTrackerUI();

// German UI: dates like "So., 29. Nov." and decimal commas.
var german = CultureInfo.GetCultureInfo("de-DE");
CultureInfo.DefaultThreadCurrentCulture = german;
CultureInfo.DefaultThreadCurrentUICulture = german;

var host = builder.Build();

// Ask the browser to keep our IndexedDB data even under storage pressure (best effort).
try
{
    var js = host.Services.GetRequiredService<IJSRuntime>();
    await using var idb = await js.InvokeAsync<IJSObjectReference>("import", "./js/idb.js");
    await idb.InvokeAsync<bool>("requestPersistence");
}
catch (JSException)
{
    // Not supported: data still persists, just without the eviction guarantee.
}

await host.RunAsync();
