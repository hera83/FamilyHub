using System.Net;

namespace web.Managers.Recipes.Dtos;

/// <summary>
/// A failed call to the Mambeno API. <see cref="Problem"/> tells the screen what to say; the message is short and Danish, because the
/// family sees it. It never contains the key. The Mambeno client's own exception (with the endpoint and the API's answer, for the log)
/// is the inner exception.
/// </summary>
public class MambenoException(
    HttpStatusCode statusCode,
    MambenoProblem problem,
    string message,
    HttpStatusCode? upstreamStatusCode = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>The status code the app answers with (see GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    public MambenoProblem Problem { get; } = problem;

    /// <summary>The API's own status code, or null if it could not be reached.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
