using System.Text.Json;
using NCache.Common.DTOs.Responses;
using NCache.Common.Models;

namespace NCache.Enterprise.RestAPI.Services;

public interface ICacheService
{
    Task<JsonElement?> GetAsync(string key);
    Task<bool> AddAsync(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup);
    Task InsertAsync(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup);
    Task<JsonElement?> GetAndRemoveAsync(string key);
    Task<bool> RemoveAsync(string key);
    Task<bool> ContainsAsync(string key);

    Task<BulkGetResponse> GetBulkAsync(IEnumerable<string> keys);
    Task<BulkWriteResponse> AddBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup)> items);
    Task<BulkWriteResponse> InsertBulkAsync(IEnumerable<(string key, JsonElement value, ExpiryOptions? expiry, string[]? tags, string? group, string? subGroup)> items);
    Task<BulkRemoveResponse> RemoveBulkAsync(IEnumerable<string> keys);

    Task<long> CountAsync();
    Task<KeysResponse> GetKeysAsync(int skip, int take);
    Task ClearAsync();
    Task<CacheStatsResponse> GetStatsAsync();

    // Enterprise-only
    Task<IEnumerable<string>> GetKeysByTagAsync(string[] tags, TagSearchOption option);
    Task<TagItemsResponse> GetByTagAsync(string[] tags, TagSearchOption option);
    Task RemoveByTagAsync(string[] tags, TagSearchOption option);

    Task<BulkGetResponse> GetGroupDataAsync(string group, string? subGroup);
    Task<IEnumerable<string>> GetGroupKeysAsync(string group, string? subGroup);
    Task RemoveGroupAsync(string group, string? subGroup);
}
