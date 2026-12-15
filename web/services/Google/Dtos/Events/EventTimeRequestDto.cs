namespace web.Services.Google.Dtos.Events;

/// <summary>Start or end of a new event: either <see cref="Date"/> (yyyy-MM-dd) or <see cref="DateTime"/> (RFC 3339). The other is left out.</summary>
public sealed record EventTimeRequestDto
{
    public string? Date { get; init; }

    public string? DateTime { get; init; }
}
