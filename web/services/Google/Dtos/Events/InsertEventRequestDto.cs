namespace web.Services.Google.Dtos.Events;

/// <summary>A new event: title and time. Everything else is left to Google's defaults.</summary>
public sealed record InsertEventRequestDto
{
    public string Summary { get; init; } = string.Empty;

    public required EventTimeRequestDto Start { get; init; }

    public required EventTimeRequestDto End { get; init; }
}
