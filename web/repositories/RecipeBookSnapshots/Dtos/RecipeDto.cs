namespace web.Repositories.RecipeBookSnapshots.Dtos;

/// <summary>A recipe from the recipe book, with ingredients and method. The rules for it are in <c>managers/Recipes/Rules/RecipeRules</c>.</summary>
public sealed record RecipeDto
{
    public required int Id { get; init; }

    public required string Title { get; init; }

    /// <summary>Null when the recipe has no category (or its category no longer exists).</summary>
    public int? CategoryId { get; init; }

    /// <summary>The category's name. Empty when the recipe has none.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Material Symbols name from the recipe book, e.g. "cookie". The screens map it to their own icon.</summary>
    public string CategoryIcon { get; init; } = string.Empty;

    public int PrepTimeMinutes { get; init; }

    public int CookTimeMinutes { get; init; }

    /// <summary>Prep + cook. 0 = not filled in (common in the book): show nothing rather than "0 min".</summary>
    public int TotalTimeMinutes { get; init; }

    /// <summary>People the recipe is written for. 0 = not filled in, and then the recipe cannot be scaled.</summary>
    public int Servings { get; init; }

    public RecipeDifficulty? Difficulty { get; init; }

    public string Author { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;

    /// <summary>When the recipe was last changed (UTC).</summary>
    public DateTimeOffset LastModified { get; init; }

    /// <summary>Absolute, public address of the photo (no key needed). Null = no photo.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>In the recipe's order. Lines like "Glasur:" are sub-headings (<c>IsHeading</c>).</summary>
    public IReadOnlyList<RecipeIngredientDto> Ingredients { get; init; } = [];

    /// <summary>The method, one step per entry. A step may contain line breaks.</summary>
    public IReadOnlyList<string> Steps { get; init; } = [];
}
