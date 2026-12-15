namespace web.Services.Dexcom.Dtos.Family;

/// <summary><c>GET /api/Family/GetValues/{id}</c>: a member's stored readings in the period, oldest first. Health data: never stored or logged.</summary>
public sealed record GetValuesFamilyResponseDto
{
    public Guid MemberId { get; init; }

    /// <summary>The period's start (UTC), from and including.</summary>
    public DateTimeOffset FromUtc { get; init; }

    /// <summary>The period's end (UTC), up to but not including.</summary>
    public DateTimeOffset ToUtc { get; init; }

    /// <summary>The unit of the values: mmol/L.</summary>
    public string Unit { get; init; } = string.Empty;

    public int Count { get; init; }

    /// <summary>A reading without time or value can occur: the manager skips it.</summary>
    public List<GlucoseValueDto?> Items { get; init; } = [];
}
