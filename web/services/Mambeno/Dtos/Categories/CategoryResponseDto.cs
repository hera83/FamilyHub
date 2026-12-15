namespace web.Services.Mambeno.Dtos.Categories;

/// <summary>A category in Mambeno. Categories form a tree ("Asiatisk" lies under "Aftensmad").</summary>
public sealed record CategoryResponseDto
{
    public int? Id { get; init; }

    public string? Name { get; init; }

    public string? Icon { get; init; }

    public int? RecipeCount { get; init; }

    /// <summary>The category above, or null for a top-level category.</summary>
    public int? ParentId { get; init; }
}
