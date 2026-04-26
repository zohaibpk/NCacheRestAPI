using System.Text;
using System.Text.Json;
using Alachisoft.NCache.Client;
using Alachisoft.NCache.Runtime.Caching;
using Alachisoft.NCache.Runtime.Exceptions;
using NCache.Common.DTOs.Responses;
using NCache.Common.Models;

namespace NCache.OpenSource.RestAPI.Services;

public sealed class CacheService : ICacheService
{
    private readonly ICache _cache;
    private readonly string _cacheName;
    private readonly string _serverAddress;
    private readonly int _serverPort;

    public CacheService(ICache cache, string cacheName, string serverAddress, int serverPort)
    {
        _cache = cache;
        _cacheName = cacheName;
        _serverAddress = serverAddress;
        _serverPort = serverPort;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static byte[] Serialize(JsonElement value) =>
        Encoding.UTF8.GetBytes(value.GetRawText());

    private static JsonElement? Deserialize(object? raw)
    {
        if (raw is null) return null;
        byte[] bytes = raw switch
        {
            byte[] b => b,
            string s => Encoding.UTF8.GetBytes(s),
            _ => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(raw))
        };
        return JsonDocument.Parse(bytes).RootElement.Clone();
    }

    private static CacheItem BuildCacheItem(JsonElement value, ExpiryOptions? expiry)
    {
        var item = new CacheItem(Serialize(value));

        if (expiry is { Type: not ExpiryType.None } && expiry.Duration.HasValue)
        {
            item.Expiration = expiry.Type == ExpiryType.Absolute
                ? new Expiration(ExpirationType.Absolute, expiry.Duration.Value)
                : new Expiration(ExpirationType.Sliding,  expiry.Duration.Value);
        }

        return item;
    }

    // ── Single-item operations ────────────────────────────────────────────────

    public Task<JsonElement?> GetAsync(string key)
    {
        var raw = _cache.Get<object>(key);
        return Task.FromResult(Deserialize(raw));
    }

    public Task<bool> AddAsync(string key, JsonElement value, ExpiryOptions? expiry)
    {
        try
        {
            _cache.Add(key, BuildCacheItem(value, expiry));
            return Task.FromResult(true);
        }
        catch (OperationFailedException)
        {
            return Task.FromResult(false);
        }
    }

    public Task InsertAsync(string key, JsonElement value, ExpiryOptions? expiry)
    {
        _cache.Insert(key, BuildCacheItem(value, expiry), null, false);
        return Task.CompletedTask;
    }

    public Task<JsonElement?> GetAndRemoveAsync(string key)
    {
        var raw = _cache.Get<object>(key);
        if (raw is null) return Task.FromResult<JsonElement?>(null);

        try { _cache.Remove(key, null); } catch { /* key may have expired between Get and Remove */ }
        return Task.FromResult(Deserialize(raw));
    }

    public Task<bool> RemoveAsync(string key)
    {
        if (!_cache.Contains(key)) return Task.FromResult(false);
        _cache.Remove(key, null);
        return Task.FromResult(true);
    }

    public Task<bool> ContainsAsync(string key) =>
        Task.FromResult(_cache.Contains(key));

    // ── Bulk operations ───────────────────────────────────────────────────────

    public Task<BulkGetResponse> GetBulkAsync(IEnumerable<string> keys)
    {
        var keyList = keys.ToArray();
        var rawResults = _cache.GetBulk<object>(keyList);

        var response = new BulkGetResponse();
        foreach (var key in keyList)
        {
            if (rawResults.TryGetValue(key, out var raw) && raw is not null)
            {
                response.Items[key] = Deserialize(raw);
                response.FoundCount++;
            }
            else
            {
                response.Items[key] = null;
                response.MissCount++;
            }
        }
        return Task.FromResult(response);
    }

    public Task<BulkWriteResponse> AddBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry)> items)
    {
        var dict = items.ToDictionary(i => i.key, i => BuildCacheItem(i.value, i.expiry));
        var failures = _cache.AddBulk(dict);

        return Task.FromResult(new BulkWriteResponse
        {
            SuccessCount = dict.Count - failures.Count,
            FailureCount = failures.Count,
            Failures     = failures.ToDictionary(f => f.Key, f => f.Value.Message)
        });
    }

    public Task<BulkWriteResponse> InsertBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry)> items)
    {
        var dict = items.ToDictionary(i => i.key, i => BuildCacheItem(i.value, i.expiry));
        var failures = _cache.InsertBulk(dict);

        return Task.FromResult(new BulkWriteResponse
        {
            SuccessCount = dict.Count - failures.Count,
            FailureCount = failures.Count,
            Failures     = failures.ToDictionary(f => f.Key, f => f.Value.Message)
        });
    }

    public Task<BulkRemoveResponse> RemoveBulkAsync(IEnumerable<string> keys)
    {
        var keyList = keys.ToArray();
        _cache.RemoveBulk(keyList);
        return Task.FromResult(new BulkRemoveResponse { RemovedCount = keyList.Length });
    }

    // ── Admin operations ──────────────────────────────────────────────────────

    public Task<long> CountAsync() => Task.FromResult(_cache.Count);

    public Task<KeysResponse> GetKeysAsync(int skip, int take)
    {
        // NCache OpenSource 5.x does not expose a simple "get all keys" API.
        return Task.FromResult(new KeysResponse { Keys = Enumerable.Empty<string>(), Total = _cache.Count });
    }

    public Task ClearAsync()
    {
        _cache.Clear();
        return Task.CompletedTask;
    }

    public Task<CacheStatsResponse> GetStatsAsync() =>
        Task.FromResult(new CacheStatsResponse
        {
            CacheName     = _cacheName,
            ServerAddress = _serverAddress,
            ServerPort    = _serverPort,
            Count         = _cache.Count
        });
}
