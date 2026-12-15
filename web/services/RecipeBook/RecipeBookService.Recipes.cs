using System.Globalization;
using web.Services.RecipeBook.Dtos.Recipes;

namespace web.Services.RecipeBook;

// The recipes (GET, POST, PUT and DELETE /recipes).
public partial class RecipeBookService
{
    public Task<SearchRecipesResponseDto> SearchRecipesAsync(SearchRecipesRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return GetAsync<SearchRecipesResponseDto>("recipes" + ToQueryString(request), cancellationToken);
    }

    public async Task<List<RecipeResponseDto>> GetAllRecipesAsync(SearchRecipesRequestDto? request = null, CancellationToken cancellationToken = default)
    {
        var result = new List<RecipeResponseDto>();
        var current = (request ?? new SearchRecipesRequestDto()) with { Page = 1, PageSize = SearchRecipesRequestDto.MaxPageSize };
        while (true)
        {
            var page = await SearchRecipesAsync(current, cancellationToken);
            var items = (page.Items ?? []).OfType<RecipeResponseDto>().ToList();
            result.AddRange(items);
            if (items.Count == 0 || (page.Page ?? current.Page) >= (page.TotalPages ?? 0))
            {
                return result;
            }

            current = current with { Page = current.Page + 1 };
        }
    }

    public Task<RecipeResponseDto?> GetRecipeAsync(int id, CancellationToken cancellationToken = default) =>
        GetOrNullAsync<RecipeResponseDto>($"recipes/{Number(id)}", cancellationToken);

    public Task<RecipeResponseDto> CreateRecipeAsync(RecipeRequestDto request, CancellationToken cancellationToken = default) =>
        SendJsonAsync<RecipeRequestDto, RecipeResponseDto>(HttpMethod.Post, "recipes", request, cancellationToken);

    public async Task<RecipeResponseDto> UpdateRecipeAsync(int id, RecipeRequestDto request, CancellationToken cancellationToken = default)
    {
        var answer = await SendJsonOrEmptyAsync<RecipeRequestDto, RecipeResponseDto>(HttpMethod.Put, $"recipes/{Number(id)}", request, cancellationToken);
        return answer is { Id: > 0 } ? answer : await GetRecipeAsync(id, cancellationToken) ?? throw NotFound();
    }

    public Task DeleteRecipeAsync(int id, CancellationToken cancellationToken = default) =>
        DeleteAsync($"recipes/{Number(id)}", cancellationToken);

    /// <summary>The query string for <c>GET /recipes</c>, with empty filters left out.</summary>
    internal static string ToQueryString(SearchRecipesRequestDto request)
    {
        var parts = new List<string>();
        void Add(string name, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parts.Add($"{name}={Uri.EscapeDataString(value.Trim())}");
            }
        }

        Add("search", request.Search);
        Add("category", request.Category);
        Add("categoryId", request.CategoryId?.ToString(CultureInfo.InvariantCulture));
        Add("difficulty", request.Difficulty);
        Add("maxTotalMinutes", request.MaxTotalMinutes?.ToString(CultureInfo.InvariantCulture));
        foreach (var ingredient in request.Ingredients)
        {
            Add("ingredient", ingredient);
        }

        // The recipe book stores and compares UTC.
        Add("modifiedSince", request.ModifiedSince?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture));
        Add("sort", request.Sort);
        Add("page", Math.Max(1, request.Page).ToString(CultureInfo.InvariantCulture));
        Add("pageSize", Math.Clamp(request.PageSize, 1, SearchRecipesRequestDto.MaxPageSize).ToString(CultureInfo.InvariantCulture));
        return "?" + string.Join('&', parts);
    }
}
