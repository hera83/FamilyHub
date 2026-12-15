namespace web.Services.Mambeno.Dtos.Recipes;

/// <summary>A recipe as the Mambeno API sends it.</summary>
public sealed record RecipeResponseDto
{
    public int? Id { get; init; }

    public string? Title { get; init; }

    /// <summary>Mambeno's introduction to the dish.</summary>
    public string? Description { get; init; }

    /// <summary>The main category.</summary>
    public int? CategoryId { get; init; }

    public string? Category { get; init; }

    /// <summary>Every category the recipe is in.</summary>
    public List<CategoryRefResponseDto?>? Categories { get; init; }

    public int? PrepTimeMinutes { get; init; }

    public int? CookTimeMinutes { get; init; }

    public int? TotalTimeMinutes { get; init; }

    public int? Servings { get; init; }

    public string? Author { get; init; }

    public string? Notes { get; init; }

    public DateTimeOffset? LastModified { get; init; }

    public string? ImageUrl { get; init; }

    /// <summary>The recipe on mambeno.dk.</summary>
    public string? SourceUrl { get; init; }

    public List<IngredientResponseDto?>? Ingredients { get; init; }

    public List<string?>? Steps { get; init; }
}
