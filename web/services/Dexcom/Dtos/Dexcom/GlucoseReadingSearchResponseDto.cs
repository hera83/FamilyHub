namespace web.Services.Dexcom.Dtos.Dexcom;

/// <summary>Every reading in a period (<c>GET /Dexcom/Readings</c>), in the API's order.</summary>
public sealed record GlucoseReadingSearchResponseDto
{
    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    public int Count { get; init; }

    /// <summary>A reading without time or value can occur: the manager skips it.</summary>
    public List<GlucoseReadingResponseDto?> Items { get; init; } = [];
}
