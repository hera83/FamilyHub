namespace web.Managers.MealPlanAi.Dtos;

/// <summary>Why the agent did not come back with a proposal.</summary>
public enum AiPlanProblem
{
    /// <summary>The AI server or Mambeno is not set up.</summary>
    NotConfigured,

    /// <summary>The AI server could not be reached or took too long.</summary>
    AiOffline,

    /// <summary>Mambeno could not be reached or took too long.</summary>
    MambenoOffline,

    /// <summary>The model never handed in a proposal that keeps the rules within the limits (calls and time).</summary>
    NoValidPlan,

    /// <summary>Another failure: a server answered with an error (also a refused key) or something the app could not read.</summary>
    Failed,
}
