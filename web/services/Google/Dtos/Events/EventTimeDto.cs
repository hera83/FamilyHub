namespace web.Services.Google.Dtos.Events;

/// <summary>Start or end: a date for all-day events, otherwise a time.</summary>
public sealed record EventTimeDto
{
    /// <summary>yyyy-MM-dd for all-day events.</summary>
    public string? Date { get; init; }

    public DateTimeOffset? DateTime { get; init; }

    public string? TimeZone { get; init; }
}
