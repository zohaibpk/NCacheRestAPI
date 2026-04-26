using System.ComponentModel.DataAnnotations;

namespace NCache.Common.DTOs.Requests;

public class GroupOperationRequest
{
    [Required]
    public string Group { get; set; } = string.Empty;

    public string? SubGroup { get; set; }
}
