using web.Repositories.Dinners.Dtos;

namespace web.Managers.MealPlanAi.Dtos;

/// <summary>
/// How the last job ended, once its dishes were saved (<c>IMealPlanAiManager.LastOutcome</c>): for the status on Madplan-indstillinger
/// and "Fortryd" on Madplan. In memory only.
/// </summary>
public sealed record AiPlanOutcome
{
    /// <summary>The Monday of the week.</summary>
    public required DateOnly Week { get; init; }

    public required AiPlanTrigger Trigger { get; init; }

    public required DateTimeOffset FinishedAt { get; init; }

    /// <summary>The days that were empty when the job started.</summary>
    public int Days { get; init; }

    /// <summary>The dishes saved: only on days that were still empty when the proposal was done.</summary>
    public IReadOnlyList<DinnerDto> Saved { get; init; } = [];

    /// <summary>The proposal met the family's wishes and used the ingredients (true without either).</summary>
    public bool WishesMet { get; init; }

    /// <summary>The job had the family's wishes (Madplan-indstillinger).</summary>
    public bool HasWishes { get; init; }

    /// <summary>The job had ingredients the family wanted used (the AI button's dialog).</summary>
    public bool HasIngredients { get; init; }

    /// <summary>Why nothing was saved. Null = the proposal was saved (or there were no empty days).</summary>
    public AiPlanProblem? Problem { get; init; }

    /// <summary>When Sunday's run tries again (the AI server or Mambeno did not answer). Null = not tried again.</summary>
    public DateTimeOffset? RetryAt { get; init; }
}
