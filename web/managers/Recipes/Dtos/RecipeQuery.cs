using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.Recipes.Dtos;

/// <summary>Filters for a search in the local copy of the recipe book. All filters combine (AND), and every match is returned.</summary>
public sealed record RecipeQuery
{
    /// <summary>Free text in title, category, notes or ingredient names.</summary>
    public string? Search { get; init; }

    /// <summary>Exact category name. <see cref="CategoryId"/> is usually the better choice.</summary>
    public string? Category { get; init; }

    public int? CategoryId { get; init; }

    public RecipeDifficulty? Difficulty { get; init; }

    /// <summary>Max prep + cook in minutes.</summary>
    public int? MaxTotalMinutes { get; init; }

    /// <summary>Each text must be part of an ingredient name in the recipe ("mel" matches "Hvedemel").</summary>
    public IReadOnlyList<string> Ingredients { get; init; } = [];

    /// <summary>Only recipes changed at or after this time.</summary>
    public DateTimeOffset? ModifiedSince { get; init; }

    public RecipeSort Sort { get; init; } = RecipeSort.Title;
}
