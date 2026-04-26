using System.Text.Json;

namespace NCache.Common.DTOs.Responses;

public class BulkGetResponse
{
    public Dictionary<string, JsonElement?> Items { get; set; } = new();
    public int FoundCount { get; set; }
    public int MissCount { get; set; }
}

public class BulkWriteResponse
{
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public Dictionary<string, string> Failures { get; set; } = new();
}

public class BulkRemoveResponse
{
    public int RemovedCount { get; set; }
    public Dictionary<string, string> Failures { get; set; } = new();
}
