using web.Services.RecipeBook.Dtos.Categories;
using web.Services.RecipeBook.Dtos.Lookups;
using web.Services.RecipeBook.Dtos.Recipes;

namespace web.Services.RecipeBook.Interfaces;

/// <summary>Every call in the recipe book's API (<c>/api/v1</c>), one method per endpoint. Throws <see cref="RecipeBookException"/>.</summary>
public interface IRecipeBookService
{
    /// <summary>The key and the address are set (<c>RecipeBook:ApiKey</c>, <c>RecipeBook:BaseUrl</c>).</summary>
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /recipes</c>: one page of recipes matching the filters.</summary>
    Task<SearchRecipesResponseDto> SearchRecipesAsync(SearchRecipesRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Every recipe matching the filters, following the pages 200 at a time. Without filters: the whole book.</summary>
    Task<List<RecipeResponseDto>> GetAllRecipesAsync(SearchRecipesRequestDto? request = null, CancellationToken cancellationToken = default);

    /// <summary><c>GET /recipes/{id}</c>. Null if the recipe does not exist.</summary>
    Task<RecipeResponseDto?> GetRecipeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary><c>POST /recipes</c>. A category given by name is created if missing. The author is "Mor" when none is given.</summary>
    Task<RecipeResponseDto> CreateRecipeAsync(RecipeRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>PUT /recipes/{id}</c>: replaces every field, ingredient and step. The photo is kept.</summary>
    Task<RecipeResponseDto> UpdateRecipeAsync(int id, RecipeRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>DELETE /recipes/{id}</c>: also deletes ingredients, steps and the photo.</summary>
    Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default);

    /// <summary><c>PUT /recipes/{id}/image</c>: uploads or replaces the photo (see <see cref="RecipeImages"/>). Returns the recipe with its new address.</summary>
    Task<RecipeResponseDto> SetRecipeImageAsync(int id, Stream image, string fileName, CancellationToken cancellationToken = default);

    /// <summary><c>DELETE /recipes/{id}/image</c>.</summary>
    Task RemoveRecipeImageAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads a photo from its address (a recipe's <c>imageUrl</c>) without the key, because it may be on another host.
    /// At most 10 MB and 10 seconds (<see cref="RecipeBookHttpClientFactory.ImageTimeout"/>).
    /// </summary>
    Task<byte[]> DownloadImageAsync(string imageUrl, CancellationToken cancellationToken = default);

    /// <summary><c>GET /categories</c>: with the number of recipes in each.</summary>
    Task<List<CategoryResponseDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary><c>GET /categories/{id}</c>. Null if it does not exist.</summary>
    Task<CategoryResponseDto?> GetCategoryAsync(int id, CancellationToken cancellationToken = default);

    /// <summary><c>POST /categories</c>. A name already in use gives 409 (<see cref="RecipeBookProblem.Conflict"/>).</summary>
    Task<CategoryResponseDto> CreateCategoryAsync(CategoryRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>PUT /categories/{id}</c>: renames and/or changes the icon (null icon = keep). Every recipe in it follows.</summary>
    Task<CategoryResponseDto> UpdateCategoryAsync(int id, CategoryRequestDto request, CancellationToken cancellationToken = default);

    /// <summary><c>DELETE /categories/{id}</c>: the recipes are kept, without a category.</summary>
    Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);

    /// <summary><c>GET /lookups</c>: difficulties, categories, units and ingredient names in one call.</summary>
    Task<LookupsResponseDto> GetLookupsAsync(CancellationToken cancellationToken = default);
}
