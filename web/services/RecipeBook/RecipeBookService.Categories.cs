using web.Services.RecipeBook.Dtos.Categories;

namespace web.Services.RecipeBook;

// The categories (GET, POST, PUT and DELETE /categories).
public partial class RecipeBookService
{
    public async Task<List<CategoryResponseDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        [.. (await GetAsync<List<CategoryResponseDto?>>("categories", cancellationToken)).OfType<CategoryResponseDto>()];

    public Task<CategoryResponseDto?> GetCategoryAsync(int id, CancellationToken cancellationToken = default) =>
        GetOrNullAsync<CategoryResponseDto>($"categories/{Number(id)}", cancellationToken);

    public Task<CategoryResponseDto> CreateCategoryAsync(CategoryRequestDto request, CancellationToken cancellationToken = default) =>
        SendJsonAsync<CategoryRequestDto, CategoryResponseDto>(HttpMethod.Post, "categories", request, cancellationToken);

    public async Task<CategoryResponseDto> UpdateCategoryAsync(int id, CategoryRequestDto request, CancellationToken cancellationToken = default)
    {
        var answer = await SendJsonOrEmptyAsync<CategoryRequestDto, CategoryResponseDto>(HttpMethod.Put, $"categories/{Number(id)}", request, cancellationToken);
        return answer is { Id: > 0 } ? answer : await GetCategoryAsync(id, cancellationToken) ?? throw NotFound();
    }

    public Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default) =>
        DeleteAsync($"categories/{Number(id)}", cancellationToken);
}
