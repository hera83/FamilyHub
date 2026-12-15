namespace web.Services.Dexcom.Dtos.Dexcom;

/// <summary>One sensor reading as the API sends it (<c>GET /Dexcom/Latest</c> and the items of <c>GET /Dexcom/Readings</c>).</summary>
public sealed record GlucoseReadingResponseDto
{
    /// <summary>When the sensor measured it, with the household's offset (e.g. <c>+02:00</c>).</summary>
    public DateTimeOffset? Time { get; init; }

    /// <summary>mmol/L, e.g. 6.4.</summary>
    public double? ValueMmolL { get; init; }

    /// <summary>Dexcom's own trend name, e.g. <c>Flat</c> or <c>SingleDown</c>.</summary>
    public string? Trend { get; init; }
}
