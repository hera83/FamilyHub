namespace web.Managers.MealPlanAi.Dtos;

/// <summary>Why the AI server could not be used (from <c>AiServerErrors</c>).</summary>
public enum AiServerProblem
{
    /// <summary>No answer: the network, the address, or a call that took too long.</summary>
    Offline,

    /// <summary>The server refused the app's key (401 or 403).</summary>
    Unauthorized,

    /// <summary>Any other error answer, or an answer the service could not read.</summary>
    Failed,
}
