using System.Text.Json;
using FitnessTracker.Core.Services;
using Microsoft.JSInterop;

namespace FitnessTracker.Web.Storage;

/// <summary>
/// Write-through cache over one IndexedDB object store. The store is read once on first access;
/// afterwards reads are served from memory (as fresh copies, so callers can mutate freely)
/// and every write goes straight to IndexedDB.
/// </summary>
public sealed class IndexedDbStore<T>(IJSRuntime js, string storeName, Func<T, Guid> keyOf) : IAsyncDisposable
    where T : class
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IJSObjectReference? _module;
    private Dictionary<Guid, string>? _cache;

    private async Task<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/idb.js");

    private async Task<Dictionary<Guid, string>> CacheAsync()
    {
        if (_cache is not null) return _cache;
        await _lock.WaitAsync();
        try
        {
            if (_cache is not null) return _cache;
            var module = await ModuleAsync();
            var rows = await module.InvokeAsync<string[][]>("getAll", storeName);
            _cache = rows
                .Where(r => Guid.TryParse(r[0], out _))
                .ToDictionary(r => Guid.Parse(r[0]), r => r[1]);
            return _cache;
        }
        finally
        {
            _lock.Release();
        }
    }

    private static T Deserialize(string json) => JsonSerializer.Deserialize<T>(json, JsonDefaults.Options)!;
    private static string Serialize(T item) => JsonSerializer.Serialize(item, JsonDefaults.Options);

    public async Task<IReadOnlyList<T>> GetAllAsync() => (await CacheAsync()).Values.Select(Deserialize).ToList();

    public async Task<T?> GetAsync(Guid id) =>
        (await CacheAsync()).TryGetValue(id, out var json) ? Deserialize(json) : null;

    public async Task SaveAsync(T item)
    {
        var cache = await CacheAsync();
        var key = keyOf(item);
        var json = Serialize(item);
        await (await ModuleAsync()).InvokeVoidAsync("put", storeName, key.ToString(), json);
        cache[key] = json;
    }

    public async Task DeleteAsync(Guid id)
    {
        var cache = await CacheAsync();
        await (await ModuleAsync()).InvokeVoidAsync("remove", storeName, id.ToString());
        cache.Remove(id);
    }

    public async Task ReplaceAllAsync(IEnumerable<T> items)
    {
        var entries = items.ToDictionary(keyOf, Serialize);
        await (await ModuleAsync()).InvokeVoidAsync(
            "replaceAll", storeName, entries.Select(kv => new[] { kv.Key.ToString(), kv.Value }).ToArray());
        _cache = entries;
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
        }
        _lock.Dispose();
    }
}
