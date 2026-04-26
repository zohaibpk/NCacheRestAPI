namespace NCache.Common.Models;

public class ExpiryOptions
{
    public ExpiryType Type { get; set; } = ExpiryType.None;

    /// <summary>ISO 8601 duration, e.g. "00:30:00" for 30 minutes.</summary>
    public TimeSpan? Duration { get; set; }
}

public enum ExpiryType
{
    None,
    Absolute,
    Sliding
}
