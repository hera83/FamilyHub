using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlanAi.Dtos;

/// <summary>One dinner the agent planned: a main course on <paramref name="Date"/>.</summary>
/// <param name="Key">The dish as AI knew it ("bog:12", "mambeno:345").</param>
/// <param name="Recipe">
/// The recipe book's recipe (<paramref name="Key"/> is the book's), or a recipe from Mambeno as the meal plan keeps it with the dish
/// (<c>Inspiration.ToRecipe</c>, <c>MambenoId</c> set). A dish from Mambeno the book has (same title) is the book's.
/// </param>
public sealed record AiPlannedDish(DateOnly Date, AiDishKey Key, RecipeDto Recipe);
