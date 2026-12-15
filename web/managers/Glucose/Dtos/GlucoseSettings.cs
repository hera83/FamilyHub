namespace web.Managers.Glucose.Dtos;

/// <summary>
/// The family's target range, how the page starts and which family members are shown: shared by every screen (the table
/// GlucosePreferences in app.db).
/// Changed under Dexcom → the gear. <c>settings.Normalized()</c> (Rules) keeps the values within the limits below.
/// </summary>
public sealed record GlucoseSettings
{
    /// <summary>The usual target range for type 1 diabetes: 3,9–10,0 mmol/L.</summary>
    public const decimal DefaultLow = 3.9m;
    public const decimal DefaultHigh = 10.0m;

    /// <summary>The graph's period when nothing else is chosen.</summary>
    public const int DefaultChartHours = 24;

    /// <summary>The steppers' limits. Low and high cannot meet, so the range is always valid.</summary>
    public const decimal MinLow = 3.0m;
    public const decimal MaxLow = 6.0m;
    public const decimal MinHigh = 7.0m;
    public const decimal MaxHigh = 20.0m;

    /// <summary>The graph's periods (hours).</summary>
    public static IReadOnlyList<int> ChartHourOptions { get; } = [1, 3, 6, 12, 24];

    /// <summary>Below this is low (red). Inclusive: exactly 3,9 is in range.</summary>
    public decimal LowMmolL { get; init; } = DefaultLow;

    /// <summary>Above this is high (yellow). Inclusive: exactly 10,0 is in range.</summary>
    public decimal HighMmolL { get; init; } = DefaultHigh;

    /// <summary>The graph's period when the page opens.</summary>
    public int ChartHours { get; init; } = DefaultChartHours;

    /// <summary>
    /// The glucose API's ids of the family members shown. Null = the family has not chosen yet, so every member is shown;
    /// once chosen, a new member is shown only when it is switched on. Empty = none.
    /// </summary>
    public IReadOnlyList<Guid>? ShownMemberIds { get; init; }
}
