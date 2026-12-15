namespace web.Services.Dexcom.Dtos.Family;

/// <summary>
/// <c>GET /api/Family/GetStatistics/{id}</c>: statistics for a member's stored readings in the period, one decimal. Without readings
/// <see cref="ReadingCount"/> is 0 and the numbers are null.
/// </summary>
public sealed record GetStatisticsFamilyResponseDto
{
    public Guid MemberId { get; init; }

    public DateTimeOffset FromUtc { get; init; }

    public DateTimeOffset ToUtc { get; init; }

    /// <summary>The unit of the limits and the values: mmol/L.</summary>
    public string Unit { get; init; } = string.Empty;

    public double Low { get; init; }

    public double High { get; init; }

    public int ReadingCount { get; init; }

    /// <summary>Possible readings (one every 5 minutes) in the period up to now.</summary>
    public int ExpectedReadingCount { get; init; }

    /// <summary><see cref="ReadingCount"/> in percent of <see cref="ExpectedReadingCount"/> (at most 100).</summary>
    public double? CoveragePercent { get; init; }

    /// <summary>Time in range in percent, from and including Low to and including High.</summary>
    public double? InRangePercent { get; init; }

    public double? BelowRangePercent { get; init; }

    public double? AboveRangePercent { get; init; }

    public double? Average { get; init; }

    public double? StandardDeviation { get; init; }

    public double? Minimum { get; init; }

    public double? Maximum { get; init; }

    /// <summary>The standard deviation in percent of the average. Below 36 % counts as stable.</summary>
    public double? CoefficientOfVariationPercent { get; init; }

    /// <summary>Estimated HbA1c (Glucose Management Indicator) in %. An estimate, not a blood test.</summary>
    public double? GmiPercent { get; init; }

    /// <summary>Estimated HbA1c (GMI) in mmol/mol, the Danish unit.</summary>
    public double? GmiMmolPerMol { get; init; }
}
