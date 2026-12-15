namespace web.Services.Dexcom.Dtos.Family;

/// <summary>One sensor reading as the API sends it. Nullable, so one bad reading does not fail the whole period.</summary>
public sealed record GlucoseValueDto
{
    /// <summary>When the sensor measured it (UTC).</summary>
    public DateTimeOffset? TimestampUtc { get; init; }

    /// <summary>mmol/L with one decimal, e.g. 6.4.</summary>
    public double? Value { get; init; }

    /// <summary>Dexcom's trend name, e.g. <c>Flat</c>, <c>SingleDown</c>, <c>NotComputable</c>, <c>RateOutOfRange</c>, <c>None</c> or <c>Unknown</c>.</summary>
    public string? Trend { get; init; }
}
