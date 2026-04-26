using System.Text.Json;
using NCache.Common.DTOs.Responses;
using NCache.Common.Models;

namespace NCache.OpenSource.RestAPI.Services;

public interface ICacheService
{
    Task<JsonElement?> GetAsync(string key);
    Task<bool> AddAsync(string key, JsonElement value, ExpiryOptions? expiry);
    Task InsertAsync(string key, JsonElement value, ExpiryOptions? expiry);
    Task<JsonElement?> GetAndRemoveAsync(string key);
    Task<bool> RemoveAsync(string key);
    Task<bool> ContainsAsync(string key);

    Task<BulkGetResponse> GetBulkAsync(IEnumerable<string> keys);
    Task<BulkWriteResponse> AddBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry)> items);
    Task<BulkWriteResponse> InsertBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry)> items);
    Task<BulkRemoveResponse> RemoveBulkAsync(IEnumerable<string> keys);

    Task<long> CountAsync();
    Task<KeysResponse> GetKeysAsync(int skip, int take);
    Task ClearAsync();
    Task<CacheStatsResponse> GetStatsAsync();
}
