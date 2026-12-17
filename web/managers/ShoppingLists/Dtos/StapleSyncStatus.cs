using web.Managers.Recipes.Dtos;

namespace web.Managers.ShoppingLists.Dtos;

/// <summary>
/// Where the shopping list's staples come from: the local copy of Mambeno's ingredient list, and how fresh it is. Shown on
/// Madplan-indstillinger with an InfoBox, never with toasts.
/// </summary>
public sealed record StapleSyncStatus
{
    public static StapleSyncStatus Never { get; } = new();

    /// <summary>How many ingredients the copy has. 0 = no copy yet: the catalogue says which groceries are staples.</summary>
    public int Ingredients { get; init; }

    /// <summary>How many of them Mambeno registers as staples.</summary>
    public int Staples { get; init; }

    /// <summary>When the list was last fetched (or, after a restart, when the copy was saved), in the household's time.</summary>
    public DateTimeOffset? LastSuccess { get; init; }

    public DateTimeOffset? LastAttempt { get; init; }

    /// <summary>Why the last fetch failed. Null = it worked (or has not been tried). The copy is kept.</summary>
    public MambenoProblem? Problem { get; init; }

    /// <summary>The Danish text for <see cref="Problem"/> (from <c>MambenoErrors</c>).</summary>
    public string? ProblemMessage { get; init; }
}
