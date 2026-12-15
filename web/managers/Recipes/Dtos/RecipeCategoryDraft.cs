using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.Recipes.Dtos;

/// <summary>The data for creating or renaming a category.</summary>
public sealed record RecipeCategoryDraft
{
    public const string DefaultIcon = RecipeCategoryDto.DefaultIcon;
    public const int MaxNameLength = 100;
    public const int MaxIconLength = 50;

    public required string Name { get; init; }

    /// <summary>Material Symbols name. Null: "cookie" when creating, unchanged when renaming.</summary>
    public string? Icon { get; init; }
}
