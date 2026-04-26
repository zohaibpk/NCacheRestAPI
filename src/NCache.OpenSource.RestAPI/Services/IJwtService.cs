namespace NCache.OpenSource.RestAPI.Services;

public interface IJwtService
{
    string GenerateToken(string connectionId, string cacheName, string serverAddress, int serverPort, int expiryHours);
    bool TryValidateToken(string token, out string? connectionId);
}
