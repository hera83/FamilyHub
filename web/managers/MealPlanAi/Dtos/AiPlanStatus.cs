namespace web.Managers.MealPlanAi.Dtos;

/// <summary>The agent's state for the screens (<c>IMealPlanAiManager.Status</c>, <c>Changed</c> when it changes). In memory only.</summary>
public sealed record AiPlanStatus
{
    public static AiPlanStatus Idle { get; } = new();

    /// <summary>The Monday of the week being planned, or of the last week planned when <see cref="Phase"/> is idle. Null = none yet.</summary>
    public DateOnly? Week { get; init; }

    public AiPlanTrigger? Trigger { get; init; }

    public AiPlanPhase Phase { get; init; } = AiPlanPhase.Idle;

    /// <summary>Calls to the model so far (the running job, or the last one).</summary>
    public int Calls { get; init; }

    /// <summary>Why the last job came back without a proposal. Null while running, or when it had one.</summary>
    public AiPlanProblem? Problem { get; init; }

    public bool IsRunning => Phase != AiPlanPhase.Idle;
}
