namespace web.Services.Dexcom.Dtos.Health;

/// <summary><c>GET /api/Health/Get</c>: whether the API is running. Sent without a key.</summary>
public sealed record GetHealthResponseDto
{
    /// <summary>"Healthy" when the API is running.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>The server's time (UTC).</summary>
    public DateTimeOffset TimestampUtc { get; init; }
}
