namespace NCache.Common.DTOs.Responses;

public class ConnectResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string CacheName { get; set; } = string.Empty;
    public string ServerAddress { get; set; } = string.Empty;
    public int ServerPort { get; set; }
}
