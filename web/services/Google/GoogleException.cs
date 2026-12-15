using System.Net;

namespace web.Services.Google;

/// <summary>A failed call to Google. The message never contains tokens or the client secret.</summary>
public class GoogleException(
    HttpStatusCode statusCode,
    GoogleErrorKind kind,
    string message,
    HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>The status code the app answers with (see GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    public GoogleErrorKind Kind { get; } = kind;

    /// <summary>Google's own status code, or null if Google could not be reached.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
