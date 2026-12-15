namespace web.Managers.Recipes.Dtos;

/// <summary>One page of search results.</summary>
public sealed record MambenoRecipePage
{
    public required IReadOnlyList<MambenoRecipe> Items { get; init; }

    public int TotalCount { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalPages { get; init; }

    public bool HasMore => Page < TotalPages;
}
