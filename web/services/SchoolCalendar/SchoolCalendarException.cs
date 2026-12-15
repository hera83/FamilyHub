using System.Net;

namespace web.Services.SchoolCalendar;

/// <summary>
/// A school calendar link that could not be fetched or read. <see cref="Problem"/> tells the screen what to say; the message
/// is Danish, because the family sees it. It never contains the link, which holds a private key.
/// </summary>
public class SchoolCalendarException(
    HttpStatusCode statusCode,
    SchoolCalendarProblem problem,
    string message,
    HttpStatusCode? upstreamStatusCode = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>The status code the app answers with (see GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    public SchoolCalendarProblem Problem { get; } = problem;

    /// <summary>The status code from the school's server, or null if it could not be reached.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;

    /// <summary>A link that is not an http(s) or webcal address.</summary>
    public static SchoolCalendarException InvalidLink() => new(HttpStatusCode.BadRequest, SchoolCalendarProblem.InvalidLink,
        "Skriv et link, der starter med https:// eller webcal://.");
}
