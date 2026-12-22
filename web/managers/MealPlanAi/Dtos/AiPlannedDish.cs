using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlanAi.Dtos;

/// <summary>One dinner the agent planned: a main course on <paramref name="Date"/>.</summary>
/// <param name="Key">The dish as AI knew it ("bog:12", "mambeno:345", "egen:1").</param>
/// <param name="Recipe">
/// The recipe book's recipe (<paramref name="Key"/> is the book's), or a recipe from Mambeno as the meal plan keeps it with the dish
/// (<c>Inspiration.ToRecipe</c>, <c>MambenoId</c> set). A dish from Mambeno the book has (same title) is the book's when AI may take
/// from the book. Null for the family's own dish, which has no recipe.
/// </param>
/// <param name="Title">The dish's title: the recipe's, or the own dish's as the family wrote it last.</param>
public sealed record AiPlannedDish(DateOnly Date, AiDishKey Key, RecipeDto? Recipe, string Title);
