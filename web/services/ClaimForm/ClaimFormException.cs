using System.Net;

namespace web.Services.ClaimForm;

/// <summary>
/// A claim form that could not be filled. <see cref="Problem"/> tells the claim manager what kind of problem it is; the message is
/// short and Danish, because the family sees it. It never contains a name, an address, a phone number or another answer.
/// </summary>
public class ClaimFormException(
    HttpStatusCode statusCode,
    ClaimFormProblem problem,
    string message,
    Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>The status code the app answers with (see GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    public ClaimFormProblem Problem { get; } = problem;
}
