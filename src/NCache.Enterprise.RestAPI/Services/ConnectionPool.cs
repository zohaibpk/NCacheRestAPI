using System.Collections.Concurrent;
using Alachisoft.NCache.Client;
using NCache.Enterprise.RestAPI.Models;

namespace NCache.Enterprise.RestAPI.Services;

public sealed class ConnectionPool : IConnectionPool, IDisposable
{
    private readonly ConcurrentDictionary<string, ConnectionEntry> _connections = new();

    public string AddConnection(ICache cache, string cacheName, string serverAddress, int serverPort)
    {
        var connectionId = Guid.NewGuid().ToString("N");
        _connections[connectionId] = new ConnectionEntry
        {
            Cache = cache,
            CacheName = cacheName,
            ServerAddress = serverAddress,
            ServerPort = serverPort
        };
        return connectionId;
    }

    public bool TryGetConnection(string connectionId, out ConnectionEntry? entry) =>
        _connections.TryGetValue(connectionId, out entry);

    public bool RemoveConnection(string connectionId)
    {
        if (!_connections.TryRemove(connectionId, out var entry))
            return false;

        try { entry.Cache.Dispose(); } catch { /* best-effort */ }
        return true;
    }

    public IEnumerable<string> GetActiveConnectionIds() => _connections.Keys;

    public void Dispose()
    {
        foreach (var entry in _connections.Values)
            try { entry.Cache.Dispose(); } catch { /* best-effort */ }

        _connections.Clear();
    }
}
