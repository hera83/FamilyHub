namespace web.Services.RecipeBook.Dtos.Categories;

/// <summary>The body for <c>POST /categories</c> and <c>PUT /categories/{id}</c> (<c>CategoryInput</c>).</summary>
public sealed record CategoryRequestDto
{
    public string Name { get; init; } = string.Empty;

    /// <summary>Null: "cookie" when creating, unchanged when renaming.</summary>
    public string? Icon { get; init; }
}
