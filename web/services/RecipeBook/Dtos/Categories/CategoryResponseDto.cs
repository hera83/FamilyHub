namespace web.Services.RecipeBook.Dtos.Categories;

/// <summary>A category and how many recipes are in it (<c>CategoryDto</c>).</summary>
public sealed record CategoryResponseDto
{
    public int? Id { get; init; }

    public string? Name { get; init; }

    /// <summary>Material Symbols name, e.g. "cookie".</summary>
    public string? Icon { get; init; }

    public int? RecipeCount { get; init; }
}
