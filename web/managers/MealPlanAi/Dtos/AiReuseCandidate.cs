using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlanAi.Dtos;

/// <summary>A dish from the last 12 weeks' meal plans that AI may use again (<c>AiReuse</c>).</summary>
/// <param name="Title">The recipe book's title, or the title from Mambeno the last time it was planned.</param>
/// <param name="Times">How many days it was a main course in the 12 weeks.</param>
/// <param name="LastEaten">The last day it was on the meal plan in the 12 weeks.</param>
/// <param name="MambenoRecipe">For a dish from Mambeno: the recipe as it was saved the last time, so it can be planned again without asking Mambeno.</param>
public sealed record AiReuseCandidate(AiDishKey Key, string Title, int Times, DateOnly LastEaten, RecipeDto? MambenoRecipe = null);
