using web.Managers.Recipes.Dtos;
using web.Services.Mambeno.Dtos.Categories;
using web.Services.Mambeno.Dtos.Recipes;

namespace web.Managers.Recipes.Rules;

/// <summary>Translation between the Mambeno API's JSON and the inspiration's recipes. Pure functions with tests.</summary>
public static class MambenoMapping
{
    public static SearchRecipesRequestDto ToRequest(this MambenoQuery query) => new()
    {
        Search = query.Search,
        Category = query.Category,
        CategoryId = query.CategoryId,
        MaxTotalMinutes = query.MaxTotalMinutes,
        Ingredients = query.Ingredients,
        ModifiedSince = query.ModifiedSince,
        Sort = query.Sort == MambenoSort.Title ? null : query.Sort.ToString(),
        Page = query.Page,
        PageSize = query.PageSize,
    };

    /// <summary>Categories without an id or a name are left out.</summary>
    public static IReadOnlyList<MambenoCategory> ToCategories(this IEnumerable<CategoryResponseDto?> list) =>
        [.. list.Select(TryToCategory).OfType<MambenoCategory>()];

    public static MambenoCategory? TryToCategory(this CategoryResponseDto? dto) =>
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

    /// <summary>Null for a recipe without an id or a title.</summary>
    public static MambenoRecipe? TryToRecipe(this RecipeResponseDto? dto)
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
                    .Select(c => new MambenoCategoryRef(c!.Id!.Value, c.Name!.Trim())),
            ],
            PrepTimeMinutes = Math.Max(0, dto.PrepTimeMinutes ?? 0),
            CookTimeMinutes = Math.Max(0, dto.CookTimeMinutes ?? 0),
            TotalTimeMinutes = Math.Max(0, dto.TotalTimeMinutes ?? 0),
            Servings = Math.Max(0, dto.Servings ?? 0),
            Author = Text(dto.Author),
            Notes = Text(dto.Notes),
            LastModified = dto.LastModified ?? DateTimeOffset.MinValue,
            ImageUrl = OrNull(dto.ImageUrl),
            SourceUrl = OrNull(dto.SourceUrl),
            Ingredients =
            [
                .. (dto.Ingredients ?? [])
                    .Where(i => i is not null && !string.IsNullOrWhiteSpace(i.Name))
                    .Select(i => new MambenoIngredient
                    {
                        Amount = Text(i!.Amount),
                        Quantity = i.Quantity is { } q && double.IsFinite(q) ? q : null,
                        Unit = Text(i.Unit),
                        Name = i.Name!.Trim(),
                        Group = OrNull(i.Group),
                        LinkedRecipeId = i.LinkedRecipeId,
                    }),
            ],
            Steps = [.. (dto.Steps ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim())],
        };
    }

    private static string Text(string? value) => value?.Trim() ?? string.Empty;

    private static string? OrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
