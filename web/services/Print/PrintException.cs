using System.Net;

namespace web.Services.Print;

/// <summary>
/// A failed print. <see cref="Problem"/> tells the screen what kind of problem it is; the message is short and Danish, because the
/// family sees it ("Printeren svarer ikke."). It never contains the key.
/// </summary>
public class PrintException(
    HttpStatusCode statusCode,
    PrintProblem problem,
    string message,
    HttpStatusCode? upstreamStatusCode = null,
    string? upstreamDetail = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>The status code the app answers with (see GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    public PrintProblem Problem { get; } = problem;

    /// <summary>The print server's own status code, or null if it could not be reached.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;

    /// <summary>The print server's own explanation (English, from ProblemDetails), for the log only.</summary>
    public string? UpstreamDetail { get; } = upstreamDetail;
}
