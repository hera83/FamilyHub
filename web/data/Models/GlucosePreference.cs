namespace web.Data.Models;

/// <summary>
/// The family's glucose settings, shared by every screen: the target range and how many hours the graph shows. One row.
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
}
