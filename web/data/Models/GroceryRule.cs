namespace web.Data.Models;

/// <summary>How the family buys a grocery. Replaces the catalogue's way. One row per grocery key (unique index).</summary>
public class GroceryRule : EntityBase
{
    /// <summary>The longest grocery key (the cleaned ingredient name). Also used by <see cref="ShoppingMark"/>.</summary>
    public const int MaxKeyLength = 200;

    public const int MaxPackSizesLength = 100;

    public string Key { get; set; } = string.Empty;

    public bool IsStaple { get; set; }

    public BuyMode Mode { get; set; }

    public Measure? PackMeasure { get; set; }

    /// <summary>The pack sizes in base units separated by ";" ("400;500"), largest first. Invariant culture.</summary>
    public string PackSizes { get; set; } = string.Empty;

    public GrocerySection Section { get; set; }
}
