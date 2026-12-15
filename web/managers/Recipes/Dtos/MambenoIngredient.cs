namespace web.Managers.Recipes.Dtos;

/// <summary>One line in a recipe's ingredient list.</summary>
public sealed record MambenoIngredient
{
    /// <summary>The amount as written, e.g. "0.5". Empty for "salt og peber".</summary>
    public string Amount { get; init; } = "";

    /// <summary>The amount as a number, or <c>null</c> when there is none.</summary>
    public double? Quantity { get; init; }

    /// <summary>E.g. "gram", "spsk", "stk". May be empty.</summary>
    public string Unit { get; init; } = "";

    public required string Name { get; init; }

    /// <summary>The part of the dish the line belongs to, e.g. "Dressing" or "Tilbehør". <c>null</c> = no groups.</summary>
    public string? Group { get; init; }

    /// <summary>The Mambeno recipe for this ingredient, e.g. "færdige muffins" → the muffin recipe.</summary>
    public int? LinkedRecipeId { get; init; }
}
