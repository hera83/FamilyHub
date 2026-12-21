namespace web.Managers.MealPlanAi.Dtos;

/// <summary>One day in AI's proposal: the main course it suggests for the date.</summary>
public sealed record AiProposedDish(DateOnly Date, AiDishKey Key);
