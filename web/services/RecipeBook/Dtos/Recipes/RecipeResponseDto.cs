namespace web.Services.RecipeBook.Dtos.Recipes;

/// <summary>A recipe as the recipe book sends it (<c>RecipeDto</c>).</summary>
public sealed record RecipeResponseDto
{
    public int? Id { get; init; }

    public string? Title { get; init; }

    public int? CategoryId { get; init; }

    public string? Category { get; init; }

    /// <summary>Material Symbols name, e.g. "cookie".</summary>
    public string? CategoryIcon { get; init; }

    public int? PrepTimeMinutes { get; init; }

    public int? CookTimeMinutes { get; init; }

    public int? TotalTimeMinutes { get; init; }

    public int? Servings { get; init; }

    /// <summary>"Let", "Middel" or "Svær".</summary>
    public string? Difficulty { get; init; }

    public string? Author { get; init; }

    public string? Notes { get; init; }

    /// <summary>UTC, usually without an offset ("2026-09-20T16:38:45.89").</summary>
    public DateTime? LastModified { get; init; }

    /// <summary>The photo's absolute, public address.</summary>
    public string? ImageUrl { get; init; }

    public List<IngredientResponseDto?>? Ingredients { get; init; }

    public List<string?>? Steps { get; init; }
}
