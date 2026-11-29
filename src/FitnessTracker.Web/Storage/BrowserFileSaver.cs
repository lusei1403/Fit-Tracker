using FitnessTracker.UI.Services;
using Microsoft.JSInterop;

namespace FitnessTracker.Web.Storage;

/// <summary>Triggers a file download (or the share sheet, where supported) in the browser.</summary>
public sealed class BrowserFileSaver(IJSRuntime js) : IFileSaver
{
    public async Task SaveTextAsync(string fileName, string content, string contentType)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./js/files.js");
        await module.InvokeVoidAsync("saveText", fileName, content, contentType);
    }
}
