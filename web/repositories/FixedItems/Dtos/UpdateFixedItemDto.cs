namespace web.Repositories.FixedItems.Dtos;

/// <summary>Every field of a fixed item. The values are already cleaned by the shopping list's manager.</summary>
public sealed record UpdateFixedItemDto
{
    public required string Name { get; init; }

    public decimal Quantity { get; init; }

    public string Unit { get; init; } = string.Empty;

    /// <summary>Null = every week. Otherwise the Monday of its week.</summary>
    public DateOnly? Week { get; init; }
}
