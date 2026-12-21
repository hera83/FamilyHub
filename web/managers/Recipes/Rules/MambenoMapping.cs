using web.Managers.Recipes.Dtos;
using web.Services.Mambeno.Dtos;

namespace web.Managers.Recipes.Rules;

/// <summary>Translation between the Mambeno client's Dtos and the inspiration's recipes. Pure functions with tests.</summary>
public static class MambenoMapping
{
    /// <summary>
    /// The search as the client sends it. Empty filters are left out, and the page and the page size are kept within the API's limits,
    /// because the client refuses anything else before sending.
    /// </summary>
    public static SearchRecipesRequestDto ToRequest(this MambenoQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var ingredients = query.Ingredients.Where(i => !string.IsNullOrWhiteSpace(i)).Select(i => i.Trim()).ToList();
        return new SearchRecipesRequestDto
        {
            Search = OrNull(query.Search),
            Category = OrNull(query.Category),
            CategoryId = query.CategoryId,
            MaxTotalMinutes = query.MaxTotalMinutes is > 0 and var minutes ? minutes : null,
            Ingredient = ingredients.Count > 0 ? ingredients : null,

            // UTC, so the query never depends on the server's time zone.
            ModifiedSince = query.ModifiedSince?.ToUniversalTime(),

            // Never Mambeno's own working out (servings): it sends its default image instead of the dish's picture then.
            // The app works the amounts out itself (RecipeMath.ForServings), as for the recipe book's recipes.

            // Title is the API's own default.
            Sort = query.Sort == MambenoSort.Title ? null : query.Sort.ToString(),
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, MambenoQuery.MaxPageSize),
        };
    }

    /// <summary>Categories without an id or a name are left out.</summary>
    public static IReadOnlyList<MambenoCategory> ToCategories(this IEnumerable<GetCategoryByIdResponseDto?> list) =>
        [.. list.Select(TryToCategory).OfType<MambenoCategory>()];

    public static MambenoCategory? TryToCategory(this GetCategoryByIdResponseDto? dto) =>
        dto is { Id: { } id, Name: { } name } && !string.IsNullOrWhiteSpace(name)
            ? new MambenoCategory { Id = id, Name = name.Trim(), RecipeCount = Math.Max(0, dto.RecipeCount ?? 0), ParentId = dto.ParentId }
            : null;

    public static MambenoRecipePage ToPage(this SearchRecipesResponseDto dto)
    {
        // A broken recipe is skipped rather than failing the whole page.
        var items = (dto.Items ?? []).Select(TryToRecipe).OfType<MambenoRecipe>().ToList();
        var pageSize = dto.PageSize is > 0 and var size ? size : items.Count;
        var totalCount = Math.Max(dto.TotalCount ?? items.Count, items.Count);
        return new MambenoRecipePage
        {
            Items = items,
            TotalCount = totalCount,
            Page = Math.Max(1, dto.Page ?? 1),
            PageSize = pageSize,
            TotalPages = dto.TotalPages ?? (pageSize > 0 ? (int)Math.Ceiling(totalCount / (double)pageSize) : 0),
        };
    }

    /// <summary>One recipe (<c>GET /recipes/{id}</c>, the same fields as in a search). Null for a recipe without an id or a title.</summary>
    public static MambenoRecipe? TryToRecipe(this GetRecipeByIdResponseDto? dto) => dto is null ? null : new RecipeItemDto
    {
        Id = dto.Id,
        Title = dto.Title,
        CategoryId = dto.CategoryId,
        Category = dto.Category,
        CategoryIcon = dto.CategoryIcon,
        PrepTimeMinutes = dto.PrepTimeMinutes,
        CookTimeMinutes = dto.CookTimeMinutes,
        TotalTimeMinutes = dto.TotalTimeMinutes,
        Servings = dto.Servings,
        Difficulty = dto.Difficulty,
        Author = dto.Author,
        Notes = dto.Notes,
        LastModified = dto.LastModified,
        ImageUrl = dto.ImageUrl,
        Ingredients = dto.Ingredients,
        Steps = dto.Steps,
        Description = dto.Description,
        Categories = dto.Categories,
        SourceUrl = dto.SourceUrl,
        OriginalServings = dto.OriginalServings,
        ServingsDescription = dto.ServingsDescription,
    }.TryToRecipe();

    /// <summary>Null for a recipe without an id or a title.</summary>
    public static MambenoRecipe? TryToRecipe(this RecipeItemDto? dto)
    {
        if (dto is not { Id: { } id, Title: { } title } || string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        return new MambenoRecipe
        {
            Id = id,
            Title = title.Trim(),
            Description = Text(dto.Description),
            CategoryId = dto.CategoryId,
            Category = Text(dto.Category),
            Categories =
            [
                .. (dto.Categories ?? [])
                    .Where(c => c is { Id: not null } && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => new MambenoCategoryRef(c.Id!.Value, c.Name!.Trim())),
            ],
            PrepTimeMinutes = Math.Max(0, dto.PrepTimeMinutes ?? 0),
            CookTimeMinutes = Math.Max(0, dto.CookTimeMinutes ?? 0),
            TotalTimeMinutes = Math.Max(0, dto.TotalTimeMinutes ?? 0),
            Servings = Math.Max(0, dto.Servings ?? 0),
            Author = Text(dto.Author),
            Notes = Text(dto.Notes),
            LastModified = dto.LastModified ?? DateTimeOffset.MinValue,
            ImageUrl = MambenoImages.Picture(dto.ImageUrl),
            SourceUrl = OrNull(dto.SourceUrl),
            Ingredients =
            [
                .. (dto.Ingredients ?? [])
                    .Where(i => i is not null && !string.IsNullOrWhiteSpace(i.Name))
                    .Select(i => new MambenoIngredient
                    {
                        Amount = Text(i.Amount),
                        Quantity = i.Quantity is { } q && double.IsFinite(q) ? q : null,
                        Unit = Text(i.Unit),
                        Name = i.Name!.Trim(),
                        Group = OrNull(i.Group),
                        LinkedRecipeId = i.LinkedRecipeId,
                    }),
            ],
            Steps = [.. (dto.Steps ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim())],
        };
    }

    private static string Text(string? value) => value?.Trim() ?? string.Empty;

    private static string? OrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
