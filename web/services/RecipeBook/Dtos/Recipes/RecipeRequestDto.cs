namespace web.Services.RecipeBook.Dtos.Recipes;

/// <summary>The body for <c>POST /recipes</c> and <c>PUT /recipes/{id}</c> (<c>RecipeInput</c>). Null fields are left out.</summary>
public sealed record RecipeRequestDto
{
    public string Title { get; init; } = string.Empty;

    /// <summary>An existing category. Wins over <see cref="Category"/>.</summary>
    public int? CategoryId { get; init; }

    /// <summary>A category name, created by the recipe book if it does not exist.</summary>
    public string? Category { get; init; }

    public string? CategoryIcon { get; init; }

    public int PrepTimeMinutes { get; init; }

    public int CookTimeMinutes { get; init; }

    public int Servings { get; init; }

    /// <summary>"Let", "Middel" or "Svær".</summary>
    public string? Difficulty { get; init; }

    /// <summary>Null: "Mor" when creating, unchanged when replacing.</summary>
    public string? Author { get; init; }

    public string? Notes { get; init; }

    public List<IngredientRequestDto> Ingredients { get; init; } = [];

    public List<string> Steps { get; init; } = [];
}
