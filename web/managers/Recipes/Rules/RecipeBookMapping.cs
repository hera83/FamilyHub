using web.Managers.Recipes.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Services.RecipeBook.Dtos.Categories;
using web.Services.RecipeBook.Dtos.Lookups;
using web.Services.RecipeBook.Dtos.Recipes;

namespace web.Managers.Recipes.Rules;

/// <summary>Translation between the recipe book's JSON and the app's recipes. Pure functions with tests.</summary>
public static class RecipeBookMapping
{
    public static RecipeDto ToRecipe(this RecipeResponseDto dto) => new()
    {
        Id = dto.Id ?? 0,
        Title = Text(dto.Title) is { Length: > 0 } title ? title : "Uden navn",
        CategoryId = dto.CategoryId,
        Category = Text(dto.Category),
        CategoryIcon = Text(dto.CategoryIcon),
        PrepTimeMinutes = Math.Max(0, dto.PrepTimeMinutes ?? 0),
        CookTimeMinutes = Math.Max(0, dto.CookTimeMinutes ?? 0),
        TotalTimeMinutes = Math.Max(0, dto.TotalTimeMinutes ?? 0),
        Servings = Math.Max(0, dto.Servings ?? 0),
        Difficulty = RecipeRules.ParseDifficulty(dto.Difficulty),
        Author = Text(dto.Author),
        Notes = Text(dto.Notes),
        LastModified = Utc(dto.LastModified),
        ImageUrl = Text(dto.ImageUrl) is { Length: > 0 } url ? url : null,
        Ingredients = [.. (dto.Ingredients ?? []).OfType<IngredientResponseDto>().Select(ToIngredient).OfType<RecipeIngredientDto>()],
        Steps = [.. (dto.Steps ?? []).Select(s => Text(s).Replace("\r\n", "\n")).Where(s => s.Length > 0)],
    };

    /// <summary>Null for a line without a name.</summary>
    public static RecipeIngredientDto? ToIngredient(this IngredientResponseDto dto) => Text(dto.Name) is { Length: > 0 } name
        ? new RecipeIngredientDto { Amount = Text(dto.Amount), Quantity = dto.Quantity, Unit = Text(dto.Unit), Name = name }
        : null;

    public static RecipeCategoryDto ToCategory(this CategoryResponseDto dto) => new()
    {
        Id = dto.Id ?? 0,
        Name = Text(dto.Name),
        Icon = Text(dto.Icon) is { Length: > 0 } icon ? icon : RecipeCategoryDto.DefaultIcon,
        RecipeCount = Math.Max(0, dto.RecipeCount ?? 0),
    };

    /// <summary>Categories without a name are left out.</summary>
    public static IReadOnlyList<RecipeCategoryDto> ToCategories(this IEnumerable<CategoryResponseDto?>? list) =>
        [.. (list ?? []).OfType<CategoryResponseDto>().Select(ToCategory).Where(c => c.Name.Length > 0)];

    public static RecipeLookupsDto ToLookups(this LookupsResponseDto dto)
    {
        var difficulties = (dto.Difficulties ?? []).Select(RecipeRules.ParseDifficulty).OfType<RecipeDifficulty>().ToList();
        return new RecipeLookupsDto
        {
            Difficulties = difficulties.Count > 0 ? difficulties : RecipeLookupsDto.Empty.Difficulties,
            Categories = dto.Categories.ToCategories(),
            Units = [.. (dto.Units ?? []).Select(Text).Where(u => u.Length > 0)],
            Ingredients =
            [
                .. (dto.Ingredients ?? []).OfType<IngredientUsageResponseDto>()
                    .Where(i => !string.IsNullOrWhiteSpace(i.Name))
                    .Select(i => new IngredientUsageDto { Name = i.Name!.Trim(), RecipeCount = Math.Max(0, i.RecipeCount ?? 0) }),
            ],
        };
    }

    /// <summary>The body for creating or replacing a recipe: trimmed, with blank lines left out.</summary>
    public static RecipeRequestDto ToRequest(this RecipeDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        return new RecipeRequestDto
        {
            Title = draft.Title.Trim(),
            CategoryId = draft.CategoryId,
            Category = Blank(draft.Category),
            CategoryIcon = Blank(draft.CategoryIcon),
            PrepTimeMinutes = draft.PrepTimeMinutes,
            CookTimeMinutes = draft.CookTimeMinutes,
            Servings = draft.Servings,
            Difficulty = draft.Difficulty?.Label(),
            Author = Blank(draft.Author),
            Notes = draft.Notes?.Trim(),
            Ingredients =
            [
                .. draft.Ingredients
                    .Where(i => !string.IsNullOrWhiteSpace(i.Name))
                    .Select(i => new IngredientRequestDto { Amount = Blank(i.Amount), Unit = Blank(i.Unit), Name = i.Name.Trim() }),
            ],
            Steps = [.. draft.Steps.Select(s => s.Trim()).Where(s => s.Length > 0)],
        };
    }

    public static CategoryRequestDto ToRequest(this RecipeCategoryDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        return new CategoryRequestDto { Name = draft.Name.Trim(), Icon = Blank(draft.Icon) };
    }

    /// <summary>The recipe book sends UTC without an offset ("2026-09-20T16:38:45.89").</summary>
    public static DateTimeOffset Utc(DateTime? value) => value switch
    {
        null => DateTimeOffset.MinValue,
        { Kind: DateTimeKind.Unspecified } v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)),
        { } v => new DateTimeOffset(v.ToUniversalTime()),
    };

    private static string Text(string? value) => value?.Trim() ?? string.Empty;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
