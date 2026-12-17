using System.Net;
using System.Text.Json;
using web.Managers.Recipes.Dtos;

namespace web.Managers.Recipes.Rules;

/// <summary>
/// The Mambeno client's failures as a <see cref="MambenoException"/> with a short Danish message. The client throws
/// <see cref="HttpRequestException"/> (with the status code, or without when the API cannot be reached), <see cref="JsonException"/>,
/// <see cref="InvalidOperationException"/> (address or key missing) and, when a call takes too long, <see cref="OperationCanceledException"/>.
/// The API's own explanation is English, so it stays in the inner exception for the log. Pure functions, unit-tested.
/// </summary>
public static class MambenoErrors
{
    public const string OfflineMessage = "Mambeno kan ikke nås lige nu.";
    public const string NotConfiguredMessage = "Mambeno er ikke sat op endnu.";

    /// <summary>Mambeno:ApiKey or Mambeno:BaseUrl is missing. The message is the family's, the keys are in the manual and services/Mambeno/Documents.</summary>
    public static MambenoException NotConfigured(Exception? innerException = null) =>
        new(HttpStatusCode.InternalServerError, MambenoProblem.NotConfigured, NotConfiguredMessage, innerException: innerException);

    /// <summary>
    /// The failure as a <see cref="MambenoException"/>, or null if it is not a failure of the API: the caller cancelled
    /// (<paramref name="callerCancelled"/>) or a mistake in the code (e.g. a filter the client refuses before sending).
    /// </summary>
    public static MambenoException? Translate(Exception exception, bool callerCancelled) => exception switch
    {
        MambenoException => null,
        HttpRequestException { StatusCode: { } status } ex => FromStatus(status, ex),
        HttpRequestException ex => new(HttpStatusCode.BadGateway, MambenoProblem.Offline, OfflineMessage, innerException: ex),

        // Mambeno:RequestTimeoutSeconds decides how long a call may take.
        OperationCanceledException ex when !callerCancelled => new(HttpStatusCode.GatewayTimeout, MambenoProblem.Offline, OfflineMessage, innerException: ex),
        JsonException ex => new(HttpStatusCode.BadGateway, MambenoProblem.Failed, "Mambeno svarede med noget uventet.", innerException: ex),

        // The client checks the address when it is created and the key on every call.
        InvalidOperationException ex when ex is not ObjectDisposedException => NotConfigured(ex),
        _ => null,
    };

    /// <summary>A failed answer. 401 is about the app's own key (Mambeno:ApiKey), so it is not passed on as 401.</summary>
    public static MambenoException FromStatus(HttpStatusCode status, Exception? innerException = null) => status switch
    {
        HttpStatusCode.Unauthorized => new(HttpStatusCode.BadGateway, MambenoProblem.Unauthorized, "Mambeno afviste nøglen.", status, innerException),
        HttpStatusCode.Forbidden => new(HttpStatusCode.Forbidden, MambenoProblem.Unauthorized, "Mambeno afviste nøglen.", status, innerException),
        HttpStatusCode.BadRequest => new(status, MambenoProblem.Invalid, "Mambeno kunne ikke bruge søgningen.", status, innerException),
        _ => new(status, MambenoProblem.Failed, "Mambeno svarede med en fejl.", status, innerException),
    };
}
