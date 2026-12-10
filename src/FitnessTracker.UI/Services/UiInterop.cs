using Microsoft.JSInterop;

namespace FitnessTracker.UI.Services;

/// <summary>Small browser helpers from ui.js (works in browser and MAUI web views).</summary>
public sealed class UiInterop(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    private async Task<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./_content/FitnessTracker.UI/ui.js");

    public async Task VibrateAsync(params int[] pattern) =>
        await (await ModuleAsync()).InvokeVoidAsync("vibrate", pattern);

    public async Task SaveRestAsync(DateTimeOffset? endsAt, int totalSeconds, TimeSpan? pausedRemaining = null) =>
        await (await ModuleAsync()).InvokeVoidAsync("saveRest", endsAt?.ToUnixTimeMilliseconds(), totalSeconds, pausedRemaining?.TotalMilliseconds);

    public async Task<(DateTimeOffset? EndsAt, int TotalSeconds, TimeSpan? PausedRemaining)> LoadRestAsync()
    {
        var v = await (await ModuleAsync()).InvokeAsync<RestState?>("loadRest");
        return v is null
            ? (null, 0, null)
            : (DateTimeOffset.FromUnixTimeMilliseconds((long)v.EndsAtMs), v.TotalSeconds,
               v.PausedMs is > 0 and < 86_400_000 ? TimeSpan.FromMilliseconds(v.PausedMs.Value) : null);
    }

    private sealed record RestState(double EndsAtMs, int TotalSeconds, double? PausedMs);

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
        }
    }
}
