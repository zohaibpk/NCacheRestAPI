namespace NCache.Common.DTOs.Responses;

public class CacheStatsResponse
{
    public string CacheName { get; set; } = string.Empty;
    public string ServerAddress { get; set; } = string.Empty;
    public int ServerPort { get; set; }
    public long Count { get; set; }
}

public class KeysResponse
{
    public IEnumerable<string> Keys { get; set; } = Enumerable.Empty<string>();
    public long Total { get; set; }
}

public class TagItemsResponse
{
    public Dictionary<string, System.Text.Json.JsonElement?> Items { get; set; } = new();
    public int Count { get; set; }
}
