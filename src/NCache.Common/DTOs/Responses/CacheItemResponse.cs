using System.Text.Json;

namespace NCache.Common.DTOs.Responses;

public class CacheItemResponse
{
    public string Key { get; set; } = string.Empty;
    public JsonElement? Value { get; set; }
    public bool Found { get; set; }
}
