using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using NCache.Common.Models;

namespace NCache.Common.DTOs.Requests;

public class CacheItemRequest
{
    [Required]
    public string Key { get; set; } = string.Empty;

    [Required]
    public JsonElement Value { get; set; }

    public ExpiryOptions? Expiry { get; set; }

    /// <summary>Tags to associate with this item (Enterprise only).</summary>
    public string[]? Tags { get; set; }

    /// <summary>Group name (Enterprise only).</summary>
    public string? Group { get; set; }

    /// <summary>Sub-group name (Enterprise only).</summary>
    public string? SubGroup { get; set; }
}
