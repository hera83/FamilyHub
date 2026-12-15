using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.Recipes.Dtos;

/// <summary>
/// The data for creating or replacing a recipe. Check it with <c>RecipeValidation</c> before sending, and start an edit from
/// <c>RecipeDraft.From(recipe)</c> (<c>RecipeRules</c>).
/// </summary>
public sealed record RecipeDraft
{
    public const int MaxTitleLength = 200;
    public const int MaxCategoryLength = 100;
    public const int MaxIconLength = 50;
    public const int MaxAuthorLength = 100;
    public const int MaxMinutes = 100_000;
    public const int MaxServings = 1000;

    public required string Title { get; init; }

    /// <summary>An existing category. Wins over <see cref="Category"/>.</summary>
    public int? CategoryId { get; init; }

    /// <summary>A category name, created automatically if it does not exist.</summary>
    public string? Category { get; init; }

    /// <summary>Icon for a category created by <see cref="Category"/>. Ignored if the category exists.</summary>
    public string? CategoryIcon { get; init; }

    public int PrepTimeMinutes { get; init; }

    public int CookTimeMinutes { get; init; }

    public int Servings { get; init; } = 4;

    public RecipeDifficulty? Difficulty { get; init; }

    /// <summary>Null: "Mor" when creating, unchanged when replacing.</summary>
    public string? Author { get; init; }

    public string? Notes { get; init; }

    public IReadOnlyList<IngredientDraft> Ingredients { get; init; } = [];

    /// <summary>Empty steps are left out.</summary>
    public IReadOnlyList<string> Steps { get; init; } = [];
}
