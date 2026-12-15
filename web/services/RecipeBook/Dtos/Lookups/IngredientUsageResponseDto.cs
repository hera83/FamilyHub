namespace web.Services.RecipeBook.Dtos.Lookups;

/// <summary>An ingredient name used in the book and in how many recipes.</summary>
public sealed record IngredientUsageResponseDto
{
    public string? Name { get; init; }

    public int? RecipeCount { get; init; }
}
