using Alachisoft.NCache.Client;

namespace NCache.OpenSource.RestAPI.Models;

public sealed class ConnectionEntry
{
    public required ICache Cache { get; init; }
    public required string CacheName { get; init; }
    public required string ServerAddress { get; init; }
    public required int ServerPort { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
