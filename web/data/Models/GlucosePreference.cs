namespace web.Data.Models;

/// <summary>
/// The family's glucose settings, shared by every screen: the target range, how many hours the graph shows and which of the
/// glucose API's family members are shown. One row.
/// The readings themselves are never stored (health data): they are fetched again after a restart.
/// </summary>
public class GlucosePreference : EntityBase
{
    /// <summary>Below this is low, in mmol/L with one decimal.</summary>
    public decimal LowMmolL { get; set; }

    /// <summary>Above this is high, in mmol/L with one decimal.</summary>
    public decimal HighMmolL { get; set; }

    /// <summary>The graph's period in hours when the page opens.</summary>
    public int ChartHours { get; set; }

    /// <summary>
    /// The family members shown, as the glucose API's ids separated by ";". Null = the family has not chosen yet (every member is
    /// shown); empty = none. Only ids, never names or readings.
    /// </summary>
    public string? ShownMemberIds { get; set; }

    /// <summary>Room for about 50 members.</summary>
    public const int MaxShownMemberIdsLength = 2000;
}
