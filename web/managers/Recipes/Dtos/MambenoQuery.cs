namespace web.Managers.Recipes.Dtos;

/// <summary>Filters for <c>IRecipeManager.SearchInspirationAsync</c>. All filters are combined (AND).</summary>
public sealed record MambenoQuery
{
    public const int MaxPageSize = 200;

    /// <summary>The most people Mambeno works a recipe out for.</summary>
    public const int MaxServings = 100;

    /// <summary>Free text in title, description, category, notes or ingredient names. The API ignores case only for a–z, not æøå.</summary>
    public string? Search { get; init; }

    /// <summary>Exact category name.</summary>
    public string? Category { get; init; }

    public int? CategoryId { get; init; }

    /// <summary>Max total time. Recipes with unknown time (0) are left out.</summary>
    public int? MaxTotalMinutes { get; init; }

    /// <summary>Each text must be part of an ingredient name in the recipe.</summary>
    public IReadOnlyList<string> Ingredients { get; init; } = [];

    /// <summary>Only recipes changed at or after this time – for synchronisation.</summary>
    public DateTimeOffset? ModifiedSince { get; init; }

    /// <summary>
    /// 1–100: Mambeno works the amounts out for this many people (whole eggs, cloves and slices) and the recipes come back with it as
    /// their number of people. Null = each recipe's own number. Larger values are cut to 100.
    /// </summary>
    public int? Servings { get; init; }

    public MambenoSort Sort { get; init; } = MambenoSort.Title;

    /// <summary>Starts at 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>1–200. Larger values are cut to 200.</summary>
    public int PageSize { get; init; } = 50;
}
