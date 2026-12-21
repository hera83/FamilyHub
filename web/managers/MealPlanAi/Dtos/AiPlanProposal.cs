namespace web.Managers.MealPlanAi.Dtos;

/// <summary>AI's proposal for a week: a main course per empty day. Checked by <c>AiPlanValidation</c> before anything is saved.</summary>
public sealed record AiPlanProposal(IReadOnlyList<AiProposedDish> Dishes);
