namespace web.Repositories.RecipeBookSnapshots.Dtos;

/// <summary>Everything needed to fill pickers: difficulties, categories, units and ingredient names.</summary>
public sealed record RecipeLookupsDto
{
    public static RecipeLookupsDto Empty { get; } = new();

    public IReadOnlyList<RecipeDifficulty> Difficulties { get; init; } = [RecipeDifficulty.Easy, RecipeDifficulty.Medium, RecipeDifficulty.Hard];

    /// <summary>A–Å with recipe counts.</summary>
    public IReadOnlyList<RecipeCategoryDto> Categories { get; init; } = [];

    /// <summary>Units already used in the book ("dl", "gram", "spsk" …).</summary>
    public IReadOnlyList<string> Units { get; init; } = [];

    /// <summary>The most used first.</summary>
    public IReadOnlyList<IngredientUsageDto> Ingredients { get; init; } = [];
}
