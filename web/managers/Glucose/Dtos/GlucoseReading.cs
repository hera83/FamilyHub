namespace web.Managers.Glucose.Dtos;

/// <summary>One sensor reading (Dexcom measures every 5 minutes). Health data: kept in memory only, never stored or logged.</summary>
public sealed record GlucoseReading
{
    /// <summary>When the sensor measured it, with the offset the API sent.</summary>
    public required DateTimeOffset Time { get; init; }

    /// <summary>mmol/L, e.g. 6.4.</summary>
    public required double MmolL { get; init; }

    public GlucoseTrend Trend { get; init; }
}
