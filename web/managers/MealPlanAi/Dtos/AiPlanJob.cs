namespace web.Managers.MealPlanAi.Dtos;

/// <summary>A job for the agent: fill the empty days of the week containing <paramref name="Week"/>.</summary>
/// <param name="Week">Any day in the week (the week runs Monday to Sunday).</param>
/// <param name="Trigger">Who asked: Sunday's run or the AI button.</param>
/// <param name="Settings">The family's wishes and Genbrug when the job was given.</param>
/// <param name="Ingredients">
/// What the family has in the fridge or freezer and wants used, in their own words (the AI button's dialog, cleaned by
/// <c>MealPlanAiRules.CleanIngredients</c>). Empty = none, always for Sunday's run. In memory only, never saved or logged.
/// </param>
public sealed record AiPlanJob(DateOnly Week, AiPlanTrigger Trigger, MealPlanAiSettings Settings, string Ingredients = "");
