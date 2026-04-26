using System.Text;
using System.Text.Json;
using Alachisoft.NCache.Client;
using Alachisoft.NCache.Runtime.Caching;
using Alachisoft.NCache.Runtime.Exceptions;
using NCache.Common.DTOs.Responses;
using NCache.Common.Models;

namespace NCache.Enterprise.RestAPI.Services;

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

    private static CacheItem BuildCacheItem(JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup)
    {
        var item = new CacheItem(Serialize(value));

        if (expiry is { Type: not ExpiryType.None } && expiry.Duration.HasValue)
        {
            item.Expiration = expiry.Type == ExpiryType.Absolute
                ? new Expiration(ExpirationType.Absolute, expiry.Duration.Value)
                : new Expiration(ExpirationType.Sliding,  expiry.Duration.Value);
        }

        if (tags is { Length: > 0 })
            item.Tags = tags.Select(t => new Tag(t)).ToArray();

        if (group is not null)
            item.Group = group;

        return item;
    }

    // ── Single-item operations ────────────────────────────────────────────────

    public Task<JsonElement?> GetAsync(string key)
    {
        var raw = _cache.Get<object>(key, null);
        return Task.FromResult(Deserialize(raw));
    }

    public Task<bool> AddAsync(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup)
    {
        try
        {
            _cache.Add(key, BuildCacheItem(value, expiry, tags, group, subGroup), null);
            return Task.FromResult(true);
        }
        catch (OperationFailedException)
        {
            return Task.FromResult(false);
        }
    }

    public Task InsertAsync(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup)
    {
        _cache.Insert(key, BuildCacheItem(value, expiry, tags, group, subGroup), null, false);
        return Task.CompletedTask;
    }

    public Task<JsonElement?> GetAndRemoveAsync(string key)
    {
        var raw = _cache.Get<object>(key, null);
        if (raw is null) return Task.FromResult<JsonElement?>(null);

        try { _cache.Remove(key, null, null, null); } catch { /* key may have expired between Get and Remove */ }
        return Task.FromResult(Deserialize(raw));
    }

    public Task<bool> RemoveAsync(string key)
    {
        if (!_cache.Contains(key)) return Task.FromResult(false);
        _cache.Remove(key, null, null, null);
        return Task.FromResult(true);
    }

    public Task<bool> ContainsAsync(string key) =>
        Task.FromResult(_cache.Contains(key));

    // ── Bulk operations ───────────────────────────────────────────────────────

    public Task<BulkGetResponse> GetBulkAsync(IEnumerable<string> keys)
    {
        var keyList = keys.ToArray();
        var rawResults = _cache.GetBulk<object>(keyList, null);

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

    public Task<BulkWriteResponse> AddBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup)> items)
    {
        var dict = items.ToDictionary(
            i => i.key,
            i => BuildCacheItem(i.value, i.expiry, i.tags, i.group, i.subGroup));

        var failures = _cache.AddBulk(dict, null);
        return Task.FromResult(new BulkWriteResponse
        {
            SuccessCount = dict.Count - failures.Count,
            FailureCount = failures.Count,
            Failures     = failures.ToDictionary(f => f.Key, f => f.Value.Message)
        });
    }

    public Task<BulkWriteResponse> InsertBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup)> items)
    {
        var dict = items.ToDictionary(
            i => i.key,
            i => BuildCacheItem(i.value, i.expiry, i.tags, i.group, i.subGroup));

        var failures = _cache.InsertBulk(dict, null);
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
        _cache.RemoveBulk(keyList, null);
        return Task.FromResult(new BulkRemoveResponse { RemovedCount = keyList.Length });
    }

    // ── Admin operations ──────────────────────────────────────────────────────

    public Task<long> CountAsync() => Task.FromResult(_cache.Count);

    public Task<KeysResponse> GetKeysAsync(int skip, int take)
    {
        // NCache 5.x does not expose a simple "get all keys" API.
        // Key enumeration is available via the NCache Management Center or Management API.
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

    // ── Tag operations (Enterprise) ───────────────────────────────────────────

    private static Alachisoft.NCache.Client.TagSearchOptions MapTagOption(TagSearchOption option) =>
        option == TagSearchOption.All
            ? Alachisoft.NCache.Client.TagSearchOptions.ByAllTags
            : Alachisoft.NCache.Client.TagSearchOptions.ByAnyTag;

    public Task<IEnumerable<string>> GetKeysByTagAsync(string[] tags, TagSearchOption option)
    {
        var ncTags = tags.Select(t => new Tag(t));
        var keys = _cache.SearchService.GetKeysByTags(ncTags, MapTagOption(option));
        return Task.FromResult<IEnumerable<string>>(keys ?? Enumerable.Empty<string>());
    }

    public Task<TagItemsResponse> GetByTagAsync(string[] tags, TagSearchOption option)
    {
        var ncTags = tags.Select(t => new Tag(t));
        var rawItems = _cache.SearchService.GetByTags<object>(ncTags, MapTagOption(option));

        var response = new TagItemsResponse();
        if (rawItems is not null)
        {
            foreach (var kv in rawItems)
                response.Items[kv.Key] = Deserialize(kv.Value);
            response.Count = response.Items.Count;
        }
        return Task.FromResult(response);
    }

    public Task RemoveByTagAsync(string[] tags, TagSearchOption option)
    {
        var ncTags = tags.Select(t => new Tag(t));
        _cache.SearchService.RemoveByTags(ncTags, MapTagOption(option));
        return Task.CompletedTask;
    }

    // ── Group operations (Enterprise) ─────────────────────────────────────────
    // Note: NCache 5.x SearchService group methods take only group name (no sub-group).

    public Task<BulkGetResponse> GetGroupDataAsync(string group, string? subGroup)
    {
        var rawItems = _cache.SearchService.GetGroupData<object>(group);
        var response = new BulkGetResponse();
        if (rawItems is not null)
        {
            foreach (var kv in rawItems)
            {
                response.Items[kv.Key] = Deserialize(kv.Value);
                response.FoundCount++;
            }
        }
        return Task.FromResult(response);
    }

    public Task<IEnumerable<string>> GetGroupKeysAsync(string group, string? subGroup)
    {
        var keys = _cache.SearchService.GetGroupKeys(group);
        return Task.FromResult<IEnumerable<string>>(keys ?? Enumerable.Empty<string>());
    }

    public Task RemoveGroupAsync(string group, string? subGroup)
    {
        _cache.SearchService.RemoveGroupData(group);
        return Task.CompletedTask;
    }
}
