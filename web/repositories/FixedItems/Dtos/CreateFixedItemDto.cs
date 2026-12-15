namespace web.Repositories.FixedItems.Dtos;

/// <summary>A new fixed item. The values are already cleaned by the shopping list's manager.</summary>
public sealed record CreateFixedItemDto
{
    public required string Name { get; init; }

    public decimal Quantity { get; init; }

    public string Unit { get; init; } = string.Empty;

    /// <summary>Null = every week. Otherwise the Monday of its week.</summary>
    public DateOnly? Week { get; init; }
}
