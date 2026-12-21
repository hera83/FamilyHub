namespace web.Managers.MealPlanAi.Dtos;

/// <summary>What the agent is doing right now (<c>AiPlanStatus</c>).</summary>
public enum AiPlanPhase
{
    /// <summary>No job is running.</summary>
    Idle,

    /// <summary>Reading the meal plan and Mambeno's categories.</summary>
    Preparing,

    /// <summary>The model is searching for dishes.</summary>
    Searching,

    /// <summary>The code is checking a proposal against the rules.</summary>
    Checking,

    /// <summary>The model is judging a valid proposal against the family's wishes.</summary>
    Reviewing,
}
