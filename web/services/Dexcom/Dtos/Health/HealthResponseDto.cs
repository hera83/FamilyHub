namespace web.Services.Dexcom.Dtos.Health;

/// <summary>The API's own health check (<c>GET /Health</c>). It answers 503 with the same body when readings have stopped coming.</summary>
public sealed record HealthResponseDto
{
    /// <summary>"Healthy" or "Unhealthy".</summary>
    public string? Status { get; init; }

    public DateTimeOffset? TimestampUtc { get; init; }

    public DateTimeOffset? LatestReadingUtc { get; init; }

    public int? LatestReadingAgeSeconds { get; init; }

    /// <summary>Why it is not healthy (English).</summary>
    public string? Reason { get; init; }
}
