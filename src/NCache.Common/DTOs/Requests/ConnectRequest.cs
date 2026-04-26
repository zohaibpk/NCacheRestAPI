using System.ComponentModel.DataAnnotations;

namespace NCache.Common.DTOs.Requests;

public class ConnectRequest
{
    [Required]
    public string CacheName { get; set; } = string.Empty;

    [Required]
    public string ServerAddress { get; set; } = string.Empty;

    public int ServerPort { get; set; } = 9800;

    /// <summary>NCache server username (if security is enabled).</summary>
    public string? NcacheUsername { get; set; }

    /// <summary>NCache server password (if security is enabled).</summary>
    public string? NcachePassword { get; set; }

    /// <summary>Token validity in hours. Defaults to 8.</summary>
    [Range(1, 720)]
    public int TokenExpiryHours { get; set; } = 8;
}
