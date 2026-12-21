using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlans.Dtos;

/// <summary>A recipe to plan as a day's main course (<c>IMealPlanManager.FillEmptyDaysAsync</c>): from the recipe book, or from Mambeno.</summary>
public sealed record PlannedRecipe(DateOnly Date, RecipeDto Recipe);
