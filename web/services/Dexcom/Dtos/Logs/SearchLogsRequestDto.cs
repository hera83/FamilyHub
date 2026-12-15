namespace web.Services.Dexcom.Dtos.Logs;

/// <summary>The query of <c>GET /api/Logs/Search</c>. Null values are left out, so the API's standard applies.</summary>
public sealed record SearchLogsRequestDto
{
    /// <summary>The exact Serilog level, e.g. Information, Warning or Error.</summary>
    public string? Level { get; init; }

    /// <summary>Text the rendered message must contain. % and _ are searched literally.</summary>
    public string? Text { get; init; }

    /// <summary>From and including (sent in UTC).</summary>
    public DateTimeOffset? FromUtc { get; init; }

    /// <summary>Up to, but not including (sent in UTC).</summary>
    public DateTimeOffset? ToUtc { get; init; }

    /// <summary>At least 1. Null = 1.</summary>
    public int? Page { get; init; }

    /// <summary>1–500. Null = 50.</summary>
    public int? PageSize { get; init; }
}
