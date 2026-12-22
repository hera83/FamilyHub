namespace web.Managers.MealPlanAi.Dtos;

/// <summary>What the agent came back with (<c>IMealPlanAiManager.ProposeAsync</c>). Nothing is saved yet.</summary>
public sealed record AiPlanResult
{
    /// <summary>The week's Monday.</summary>
    public required DateOnly Week { get; init; }

    /// <summary>A dish for every day that was empty, by date. Empty when there was nothing to fill or there is a <see cref="Problem"/>.</summary>
    public IReadOnlyList<AiPlannedDish> Dishes { get; init; } = [];

    /// <summary>The days that were empty when the job started.</summary>
    public IReadOnlyList<DateOnly> Days { get; init; } = [];

    /// <summary>
    /// The proposal follows the family's wishes and uses the ingredients they wanted used, as the model judged it (also true when
    /// there are neither).
    /// </summary>
    public bool WishesMet { get; init; }

    /// <summary>The wishes and ingredients the best proposal did not meet, as the model wrote them (Danish). Never logged.</summary>
    public IReadOnlyList<string> WishProblems { get; init; } = [];

    /// <summary>Why there is no proposal. Null = <see cref="Dishes"/> fills the empty days (or there were none).</summary>
    public AiPlanProblem? Problem { get; init; }

    /// <summary>Calls to the model.</summary>
    public int Calls { get; init; }

    /// <summary>Tokens the AI server counted, prompt and answer together.</summary>
    public int Tokens { get; init; }

    public TimeSpan Elapsed { get; init; }

    /// <summary>A proposal that keeps the rules: every empty day has a dish.</summary>
    public bool HasProposal => Problem is null && Dishes.Count > 0;
}
