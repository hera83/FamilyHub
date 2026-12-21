using web.Managers.Recipes.Dtos;

namespace web.Managers.MealPlanAi.Dtos;

/// <summary>
/// Whether the AI server and Mambeno answered the last time <c>MealPlanAiManager.CheckAsync</c> asked them. Kept in memory only and shown
/// on Madplan-indstillinger with an InfoBox.
/// </summary>
public sealed record MealPlanAiHealth
{
    /// <summary>Not checked yet.</summary>
    public static MealPlanAiHealth Unknown { get; } = new();

    /// <summary>When the servers were asked, in the household's time. Null = not checked yet.</summary>
    public DateTimeOffset? CheckedAt { get; init; }

    /// <summary>Why the AI server did not answer. Null = it answered (or has not been asked).</summary>
    public AiServerProblem? AiProblem { get; init; }

    /// <summary>Whether the AI server has the model the meal plan uses. Null = not known (the server did not answer).</summary>
    public bool? ModelFound { get; init; }

    /// <summary>Why Mambeno did not answer. Null = it answered (or has not been asked).</summary>
    public MambenoProblem? MambenoProblem { get; init; }
}
