namespace web.Services.Mambeno.Dtos.Recipes;

/// <summary>One page of recipes from <c>GET /api/v1/recipes</c>.</summary>
public sealed record SearchRecipesResponseDto
{
    public List<RecipeResponseDto?>? Items { get; init; }

    public int? TotalCount { get; init; }

    public int? Page { get; init; }

    public int? PageSize { get; init; }

    public int? TotalPages { get; init; }
}
