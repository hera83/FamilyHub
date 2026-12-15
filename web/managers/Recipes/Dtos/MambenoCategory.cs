namespace web.Managers.Recipes.Dtos;

/// <summary>A category in Mambeno. Categories form a tree: "Asiatisk" lies under "Aftensmad".</summary>
public sealed record MambenoCategory
{
    public required int Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Recipes in the category. Some categories are empty (e.g. "Billigste opskrifter").</summary>
    public int RecipeCount { get; init; }

    /// <summary>The category above, or <c>null</c> for a top-level category.</summary>
    public int? ParentId { get; init; }

    public bool IsTopLevel => ParentId is null;
}
