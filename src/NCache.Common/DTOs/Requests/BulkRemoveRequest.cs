using System.ComponentModel.DataAnnotations;

namespace NCache.Common.DTOs.Requests;

public class BulkRemoveRequest
{
    [Required]
    [MinLength(1)]
    public string[] Keys { get; set; } = Array.Empty<string>();
}
