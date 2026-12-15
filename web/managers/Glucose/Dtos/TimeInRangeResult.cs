namespace web.Managers.Glucose.Dtos;

/// <summary>How much of a period was below, inside and above the target range.</summary>
public sealed record TimeInRangeResult
{
    public static TimeInRangeResult Empty { get; } = new();

    /// <summary>Number of readings the result is based on (Dexcom measures every 5 minutes: 288 a day).</summary>
    public int Count { get; init; }

    /// <summary>Whole percent. The three always add up to 100 (when there are readings).</summary>
    public int BelowPercent { get; init; }

    public int InRangePercent { get; init; }

    public int AbovePercent { get; init; }

    /// <summary>Mean mmol/L. Null without readings.</summary>
    public double? Average { get; init; }

    /// <summary>The oldest reading in the period: tells whether the period is covered yet.</summary>
    public DateTimeOffset? FirstReading { get; init; }

    public bool HasData => Count > 0;
}
