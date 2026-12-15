namespace web.Services.RecipeBook.Dtos.Recipes;

/// <summary>One ingredient line in a <see cref="RecipeResponseDto"/>.</summary>
public sealed record IngredientResponseDto
{
    /// <summary>As written: "2", "1½", "2-3".</summary>
    public string? Amount { get; init; }

    /// <summary>The amount as a number when the recipe book could read it.</summary>
    public double? Quantity { get; init; }

    public string? Unit { get; init; }

    public string? Name { get; init; }
}
