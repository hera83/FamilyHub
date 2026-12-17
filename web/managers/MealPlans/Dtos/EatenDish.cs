using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlans.Dtos;

/// <summary>
/// A dish the family has had on the meal plan in the last months (<c>DinnerHistory</c>): a recipe from the recipe book
/// (<paramref name="RecipeId"/>), a recipe from Mambeno kept with the dish (<paramref name="MambenoRecipe"/>) or the family's own dish.
/// </summary>
/// <param name="Title">The title the last time it was planned (the book's own title once resolved).</param>
/// <param name="LastEaten">The last day it was on the meal plan.</param>
/// <param name="Times">How many days it was on the meal plan in the period.</param>
/// <param name="MambenoRecipe">The recipe from Mambeno as it was saved the last time (<c>RecipeDto.MambenoId</c> is set). Null otherwise.</param>
public sealed record EatenDish(string Title, DateOnly LastEaten, int Times, int? RecipeId = null, RecipeDto? MambenoRecipe = null);
