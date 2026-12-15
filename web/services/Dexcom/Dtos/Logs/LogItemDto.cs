namespace web.Services.Dexcom.Dtos.Logs;

/// <summary>One line in the API's log.</summary>
public sealed record LogItemDto
{
    /// <summary>The line's number in the API's log.db.</summary>
    public long Id { get; init; }

    public DateTimeOffset TimestampUtc { get; init; }

    /// <summary>The Serilog level, e.g. Information, Warning or Error.</summary>
    public string Level { get; init; } = string.Empty;

    /// <summary>The rendered message.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>The exception with stack trace, or null.</summary>
    public string? Exception { get; init; }

    /// <summary>The line's properties as JSON, or null.</summary>
    public string? Properties { get; init; }
}
