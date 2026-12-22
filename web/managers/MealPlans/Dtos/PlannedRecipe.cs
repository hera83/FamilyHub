using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlans.Dtos;

/// <summary>
/// A dish to plan as a day's main course (<c>IMealPlanManager.FillEmptyDaysAsync</c>): a recipe from the recipe book or from Mambeno,
/// or – with no <paramref name="Recipe"/> – the family's own dish with <paramref name="Title"/>, as if they had written it themselves.
/// </summary>
/// <param name="Title">The own dish's title. Not used when there is a recipe (its title is used).</param>
public sealed record PlannedRecipe(DateOnly Date, RecipeDto? Recipe, string? Title = null);
