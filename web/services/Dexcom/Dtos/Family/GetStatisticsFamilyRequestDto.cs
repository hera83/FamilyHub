namespace web.Services.Dexcom.Dtos.Family;

/// <summary>The query of <c>GET /api/Family/GetStatistics/{id}</c>. Times are sent in UTC, limits in mmol/L.</summary>
public sealed record GetStatisticsFamilyRequestDto
{
    /// <summary>From and including. Null = 14 days before <see cref="ToUtc"/>.</summary>
    public DateTimeOffset? FromUtc { get; init; }

    /// <summary>Up to, but not including. Null = now.</summary>
    public DateTimeOffset? ToUtc { get; init; }

    /// <summary>The range's lower limit (inclusive), 2.0–25.0 and below <see cref="High"/>. Null = 3.9.</summary>
    public double? Low { get; init; }

    /// <summary>The range's upper limit (inclusive), 2.0–25.0. Null = 10.0.</summary>
    public double? High { get; init; }
}
