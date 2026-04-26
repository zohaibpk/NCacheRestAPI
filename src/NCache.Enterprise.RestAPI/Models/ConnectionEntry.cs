using Alachisoft.NCache.Client;

namespace NCache.Enterprise.RestAPI.Models;

public sealed class ConnectionEntry
{
    public required ICache Cache { get; init; }
    public required string CacheName { get; init; }
    public required string ServerAddress { get; init; }
    public required int ServerPort { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
