namespace web.Repositories.RecipeBookSnapshots.Dtos;

/// <summary>An ingredient name used in the book and in how many recipes, for suggestions.</summary>
public sealed record IngredientUsageDto
{
    public required string Name { get; init; }

    public int RecipeCount { get; init; }
}
