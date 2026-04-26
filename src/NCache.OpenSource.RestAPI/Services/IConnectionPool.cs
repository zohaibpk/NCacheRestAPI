using Alachisoft.NCache.Client;
using NCache.OpenSource.RestAPI.Models;

namespace NCache.OpenSource.RestAPI.Services;

public interface IConnectionPool
{
    string AddConnection(ICache cache, string cacheName, string serverAddress, int serverPort);
    bool TryGetConnection(string connectionId, out ConnectionEntry? entry);
    bool RemoveConnection(string connectionId);
}
