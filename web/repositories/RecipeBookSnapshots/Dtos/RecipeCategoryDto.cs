namespace web.Repositories.RecipeBookSnapshots.Dtos;

/// <summary>A category and how many recipes are in it.</summary>
public sealed record RecipeCategoryDto
{
    /// <summary>The recipe book's own default icon.</summary>
    public const string DefaultIcon = "cookie";

    public required int Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Material Symbols name, e.g. "cookie".</summary>
    public string Icon { get; init; } = DefaultIcon;

    public int RecipeCount { get; init; }
}
