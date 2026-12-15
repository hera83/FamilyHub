using web.Services.Mambeno.Dtos.Categories;
using web.Services.Mambeno.Dtos.Health;
using web.Services.Mambeno.Dtos.Recipes;

namespace web.Services.Mambeno.Interfaces;

/// <summary>Recipes from the family's own API in front of Mambeno. Read only. Throws <see cref="MambenoException"/>.</summary>
public interface IMambenoService
{
    /// <summary>The key and the address are set (<c>Mambeno:ApiKey</c>, <c>Mambeno:BaseUrl</c>).</summary>
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/v1/categories</c>: every category with its recipe count, A–Å as the API sends them.</summary>
    Task<List<CategoryResponseDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/v1/categories/{id}</c>. Null when it does not exist.</summary>
    Task<CategoryResponseDto?> GetCategoryAsync(int id, CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/v1/recipes</c>: one page of recipes matching every filter.</summary>
    Task<SearchRecipesResponseDto> SearchRecipesAsync(SearchRecipesRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>GET /api/v1/recipes/{id}</c>. Null when it does not exist.</summary>
    Task<RecipeResponseDto?> GetRecipeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary><c>GET /Health</c>: whether the API is up and its data is fresh. A 503 is a normal answer here.</summary>
    Task<HealthResponseDto> GetStatusAsync(CancellationToken cancellationToken = default);
}
