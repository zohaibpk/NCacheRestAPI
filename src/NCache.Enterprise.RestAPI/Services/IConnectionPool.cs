using Alachisoft.NCache.Client;
using NCache.Enterprise.RestAPI.Models;

namespace NCache.Enterprise.RestAPI.Services;

public interface IConnectionPool
{
    string AddConnection(ICache cache, string cacheName, string serverAddress, int serverPort);
    bool TryGetConnection(string connectionId, out ConnectionEntry? entry);
    bool RemoveConnection(string connectionId);
    IEnumerable<string> GetActiveConnectionIds();
}
