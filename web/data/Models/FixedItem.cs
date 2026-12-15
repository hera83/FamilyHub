namespace web.Data.Models;

/// <summary>A grocery on the shopping list every week ("Mælk", "Skyr"), or in one week only.</summary>
public class FixedItem : EntityBase
{
    public const int MaxNameLength = 60;

    public const int MaxUnitLength = 20;

    public string Name { get; set; } = string.Empty;

    /// <summary>0 = no amount.</summary>
    public decimal Quantity { get; set; }

    public string Unit { get; set; } = string.Empty;

    /// <summary>Null = every week. Otherwise the Monday of its week.</summary>
    public DateOnly? Week { get; set; }
}
