namespace web.Managers.MealPlanAi.Dtos;

/// <summary>The result of checking AI's proposal against the rules (<c>AiPlanValidation</c>).</summary>
/// <param name="Errors">Short Danish sentences the agent gets back and can correct the proposal by. Empty = the proposal is valid.</param>
/// <param name="Reused">How many of the proposal's dishes are from the list of dishes to reuse.</param>
public sealed record AiPlanCheck(IReadOnlyList<string> Errors, int Reused);
