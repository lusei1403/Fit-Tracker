using FitnessTracker.Core.Models;
using FitnessTracker.Core.Services;
using FitnessTracker.Core.Storage;
using Microsoft.JSInterop;

namespace FitnessTracker.UI.Services;

/// <summary>App-wide UI state: settings (unit, theme), and the effective dark/light mode.</summary>
public sealed class AppState(ISettingsRepository settingsRepository, ExerciseService exercises, IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;
    private DotNetObjectReference<AppState>? _selfRef;

    public AppSettings Settings { get; private set; } = new();
    public WeightUnit Unit => Settings.Unit;
    public string UnitLabel => UnitConverter.Label(Unit);
    public bool IsDark { get; private set; }
    public bool IsInitialized { get; private set; }

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        if (IsInitialized) return;
        await exercises.EnsureSeededAsync();
        Settings = await settingsRepository.GetAsync();
        _module = await js.InvokeAsync<IJSObjectReference>("import", "./_content/FitnessTracker.UI/ui.js");
        _selfRef = DotNetObjectReference.Create(this);
        await _module.InvokeVoidAsync("watchColorScheme", _selfRef);
        await ApplyThemeAsync();
        IsInitialized = true;
        Changed?.Invoke();
    }

    public async Task UpdateSettingsAsync(Action<AppSettings> change)
    {
        var s = await settingsRepository.GetAsync();
        change(s);
        // Apply in memory first so screens opened right after see the new value.
        Settings = s;
        Changed?.Invoke();
        await settingsRepository.SaveAsync(s);
        await ApplyThemeAsync();
        Changed?.Invoke();
    }

    /// <summary>Re-reads settings from storage (e.g. after a backup import).</summary>
    public async Task ReloadAsync()
    {
        Settings = await settingsRepository.GetAsync();
        await ApplyThemeAsync();
        Changed?.Invoke();
    }

    [JSInvokable]
    public async Task OnColorSchemeChanged()
    {
        await ApplyThemeAsync();
        Changed?.Invoke();
    }

    private async Task ApplyThemeAsync()
    {
        if (_module is null) return;
        IsDark = await _module.InvokeAsync<bool>("applyTheme", Settings.Theme.ToString().ToLowerInvariant());
    }

    public async ValueTask DisposeAsync()
    {
        _selfRef?.Dispose();
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
        }
    }
}
