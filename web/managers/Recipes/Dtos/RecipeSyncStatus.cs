using web.Services.RecipeBook;

namespace web.Managers.Recipes.Dtos;

/// <summary>How fresh the local copy of the recipe book is. Shown with an InfoBox, never with toasts.</summary>
public sealed record RecipeSyncStatus
{
    public static RecipeSyncStatus Never { get; } = new();

    /// <summary>When the whole book was last fetched, in the household's time.</summary>
    public DateTimeOffset? LastSuccess { get; init; }

    public DateTimeOffset? LastAttempt { get; init; }

    /// <summary>Why the last refresh failed. Null = it worked (or has not been tried).</summary>
    public RecipeBookProblem? Problem { get; init; }

    public bool IsRefreshing { get; init; }
}
