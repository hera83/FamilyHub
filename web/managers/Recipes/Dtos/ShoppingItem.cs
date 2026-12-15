namespace web.Managers.Recipes.Dtos;

/// <summary>One line on a combined shopping list.</summary>
public sealed record ShoppingItem
{
    /// <summary>The name as first written, e.g. "Hvedemel".</summary>
    public required string Name { get; init; }

    public string Unit { get; init; } = "";

    /// <summary>The summed quantity, or null when at least one of the amounts was not a number.</summary>
    public double? Quantity { get; init; }

    /// <summary>"900" / "1½" – or the original amounts joined ("2-3 + 1") when they could not be summed. Empty = no amount.</summary>
    public string AmountText { get; init; } = "";

    /// <summary>The recipes the item comes from (ids), for "bruges i …".</summary>
    public IReadOnlyList<int> RecipeIds { get; init; } = [];

    public string Text => string.Join(' ', new[] { AmountText, Unit, Name }.Where(p => p.Length > 0));
}
