using System.ComponentModel.DataAnnotations;
using NCache.Common.Models;

namespace NCache.Common.DTOs.Requests;

public class TagOperationRequest
{
    [Required]
    [MinLength(1)]
    public string[] Tags { get; set; } = Array.Empty<string>();

    public TagSearchOption SearchOption { get; set; } = TagSearchOption.Any;
}
