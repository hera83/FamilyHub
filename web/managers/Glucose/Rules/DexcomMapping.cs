using web.Managers.Glucose.Dtos;
using web.Services.Dexcom.Dtos.Dexcom;

namespace web.Managers.Glucose.Rules;

/// <summary>Translation from the glucose API's answers to the app's readings. Pure functions – unit-tested.</summary>
public static class DexcomMapping
{
    /// <summary>The readings, oldest first. A reading without time or value is skipped rather than failing the whole period.</summary>
    public static IReadOnlyList<GlucoseReading> ToReadings(GlucoseReadingSearchResponseDto response) =>
        [.. (response.Items ?? []).Select(ToReading).OfType<GlucoseReading>().OrderBy(r => r.Time)];

    /// <summary>A reading, or null when the time or the value is missing.</summary>
    public static GlucoseReading? ToReading(GlucoseReadingResponseDto? dto) =>
        dto is { Time: { } time, ValueMmolL: { } value } && double.IsFinite(value)
            ? new GlucoseReading { Time = time, MmolL = value, Trend = ToTrend(dto.Trend) }
            : null;

    /// <summary>Dexcom's trend name ("FortyFiveDown"), case ignored. Numbers and unknown names are <see cref="GlucoseTrend.Unknown"/>.</summary>
    public static GlucoseTrend ToTrend(string? trend) =>
        Enum.TryParse<GlucoseTrend>(trend?.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) && !int.TryParse(trend, out _)
            ? parsed
            : GlucoseTrend.Unknown;
}
