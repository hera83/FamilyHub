using web.Services.RecipeBook.Dtos.Categories;

namespace web.Services.RecipeBook.Dtos.Lookups;

/// <summary>Everything needed to fill pickers, in one call (<c>GET /lookups</c>).</summary>
public sealed record LookupsResponseDto
{
    public List<string?>? Difficulties { get; init; }

    public List<CategoryResponseDto?>? Categories { get; init; }

    public List<string?>? Units { get; init; }

    public List<IngredientUsageResponseDto?>? Ingredients { get; init; }
}
