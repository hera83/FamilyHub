namespace web.Services.RecipeBook.Dtos.Recipes;

/// <summary>One ingredient line in a <see cref="RecipeRequestDto"/>. The recipe book works out the quantity itself.</summary>
public sealed record IngredientRequestDto
{
    public string? Amount { get; init; }

    public string? Unit { get; init; }

    public string Name { get; init; } = string.Empty;
}
