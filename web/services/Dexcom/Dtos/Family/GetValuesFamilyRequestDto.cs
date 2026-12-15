namespace web.Services.Dexcom.Dtos.Family;

/// <summary>The query of <c>GET /api/Family/GetValues/{id}</c>. Sent in UTC.</summary>
public sealed record GetValuesFamilyRequestDto
{
    /// <summary>From and including. Null = 24 hours before <see cref="ToUtc"/>.</summary>
    public DateTimeOffset? FromUtc { get; init; }

    /// <summary>Up to, but not including. Null = now.</summary>
    public DateTimeOffset? ToUtc { get; init; }
}
