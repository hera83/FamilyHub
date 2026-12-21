namespace web.Managers.MealPlanAi.Dtos;

/// <summary>A job for the agent: fill the empty days of the week containing <paramref name="Week"/>.</summary>
/// <param name="Week">Any day in the week (the week runs Monday to Sunday).</param>
/// <param name="Trigger">Who asked: Sunday's run or the AI button.</param>
/// <param name="Settings">The family's wishes and Genbrug when the job was given.</param>
public sealed record AiPlanJob(DateOnly Week, AiPlanTrigger Trigger, MealPlanAiSettings Settings);
