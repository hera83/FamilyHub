namespace web.Services.Mambeno.Dtos.Health;

/// <summary>The API's own health check (<c>GET /Health</c>). It answers 503 with the same body when its data is stale.</summary>
public sealed record HealthResponseDto
{
    /// <summary>"Healthy" or "Unhealthy".</summary>
    public string? Status { get; init; }

    public DateTimeOffset? TimestampUtc { get; init; }

    /// <summary>When the API last fetched the recipes from Mambeno.</summary>
    public DateTimeOffset? DataLastUpdatedUtc { get; init; }

    /// <summary>Why it is not healthy (English).</summary>
    public string? Message { get; init; }
}
