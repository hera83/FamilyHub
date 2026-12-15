namespace web.Managers.Recipes.Dtos;

/// <summary>A category as it appears on a recipe (no count, no parent).</summary>
public sealed record MambenoCategoryRef(int Id, string Name);
