using System.Net;
using System.Text.Json;
using web.Managers.MealPlanAi.Dtos;
using web.Services.OpenAIService.Exceptions;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// The AI server's failures as an <see cref="AiServerProblem"/> with a short Danish text. The service throws
/// <see cref="OpenAIApiException"/> (an <see cref="HttpRequestException"/> with the status code; its <c>ErrorBody</c> is never logged),
/// <see cref="HttpRequestException"/> without one (no answer), <see cref="OperationCanceledException"/> (OpenAI:TimeoutSeconds or the
/// caller's own timeout) and <see cref="OpenAIProtocolException"/> (an answer it could not read). Pure functions, unit-tested.
/// </summary>
public static class AiServerErrors
{
    /// <summary>
    /// The problem, or null if it is not a failure of the AI server: the caller cancelled (<paramref name="callerCancelled"/>) or a
    /// mistake in the code.
    /// </summary>
    public static AiServerProblem? Translate(Exception exception, bool callerCancelled) => exception switch
    {
        HttpRequestException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden } => AiServerProblem.Unauthorized,
        HttpRequestException { StatusCode: not null } => AiServerProblem.Failed,
        HttpRequestException => AiServerProblem.Offline,
        OperationCanceledException when !callerCancelled => AiServerProblem.Offline,
        OpenAIProtocolException or JsonException => AiServerProblem.Failed,
        _ => null,
    };

    /// <summary>The Danish text the family sees.</summary>
    public static string Message(AiServerProblem problem) => problem switch
    {
        AiServerProblem.Offline => "AI-serveren kan ikke nås lige nu.",
        AiServerProblem.Unauthorized => "AI-serveren afviste nøglen.",
        _ => "AI-serveren svarede med en fejl.",
    };
}
