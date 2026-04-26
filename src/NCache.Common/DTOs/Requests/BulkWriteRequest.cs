using System.ComponentModel.DataAnnotations;

namespace NCache.Common.DTOs.Requests;

public class BulkWriteRequest
{
    [Required]
    [MinLength(1)]
    public CacheItemRequest[] Items { get; set; } = Array.Empty<CacheItemRequest>();
}
