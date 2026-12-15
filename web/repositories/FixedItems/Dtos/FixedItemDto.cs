namespace web.Repositories.FixedItems.Dtos;

/// <summary>A grocery on the shopping list every week ("Mælk", "Skyr", "Pålæg til madpakker"), or only in one week.</summary>
public sealed record FixedItemDto
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    /// <summary>0 = no amount (just the name on the list).</summary>
    public decimal Quantity { get; init; }

    public string Unit { get; init; } = string.Empty;

    /// <summary>Null = every week. Otherwise the Monday of the only week it is on the list.</summary>
    public DateOnly? Week { get; init; }
}
