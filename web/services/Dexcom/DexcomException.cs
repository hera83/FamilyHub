using System.Net;

namespace web.Services.Dexcom;

/// <summary>
/// A failed call to the glucose API. <see cref="Problem"/> tells the manager what kind of problem it is; the message is short and
/// Danish, because the family sees it. It never contains a key, a password or a reading.
/// </summary>
public class DexcomException(
    HttpStatusCode statusCode,
    DexcomProblem problem,
    string message,
    HttpStatusCode? upstreamStatusCode = null,
    string? upstreamDetail = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>The status code the app answers with (see GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    public DexcomProblem Problem { get; } = problem;

    /// <summary>The API's own status code, or null if it could not be reached.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;

    /// <summary>The API's own explanation (from ProblemDetails), for the log only.</summary>
    public string? UpstreamDetail { get; } = upstreamDetail;
}
