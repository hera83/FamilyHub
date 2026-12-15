namespace web.Services.RecipeBook.Dtos.Recipes;

/// <summary>The filters for <c>GET /recipes</c>. All filters combine (AND). Empty filters are left out of the address.</summary>
public sealed record SearchRecipesRequestDto
{
    public const int MaxPageSize = 200;

    /// <summary>Free text in title, category, notes or ingredient names.</summary>
    public string? Search { get; init; }

    /// <summary>Exact category name.</summary>
    public string? Category { get; init; }

    public int? CategoryId { get; init; }

    /// <summary>"Let", "Middel" or "Svær".</summary>
    public string? Difficulty { get; init; }

    /// <summary>Max prep + cook in minutes.</summary>
    public int? MaxTotalMinutes { get; init; }

    /// <summary>Each text must be part of an ingredient name in the recipe.</summary>
    public IReadOnlyList<string> Ingredients { get; init; } = [];

    /// <summary>Only recipes changed at or after this time (sent as UTC).</summary>
    public DateTimeOffset? ModifiedSince { get; init; }

    /// <summary>"LastModified" or "TotalTime". Null = by title.</summary>
    public string? Sort { get; init; }

    /// <summary>1-based.</summary>
    public int Page { get; init; } = 1;

    /// <summary>1–200.</summary>
    public int PageSize { get; init; } = 50;
}
