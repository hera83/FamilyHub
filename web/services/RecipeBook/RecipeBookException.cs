using System.Net;

namespace web.Services.RecipeBook;

/// <summary>
/// A failed call to the recipe book. <see cref="Problem"/> tells the screen what to say; the message is short and Danish, because the
/// family sees it. It never contains the key.
/// </summary>
public class RecipeBookException(
    HttpStatusCode statusCode,
    RecipeBookProblem problem,
    string message,
    HttpStatusCode? upstreamStatusCode = null,
    IReadOnlyDictionary<string, string[]>? fieldErrors = null,
    Exception? innerException = null) : Exception(message, innerException)
{
    /// <summary>The status code the app answers with (see GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    public RecipeBookProblem Problem { get; } = problem;

    /// <summary>The recipe book's own status code, or null if it could not be reached.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;

    /// <summary>The recipe book's validation errors by field ("Title", "Ingredients[0].Name" …), as it wrote them.</summary>
    public IReadOnlyDictionary<string, string[]> FieldErrors { get; } = fieldErrors ?? new Dictionary<string, string[]>();

    /// <summary>The first error for a field (case-insensitive), or null, for a field's <c>Error</c> parameter.</summary>
    public string? FieldError(string field) =>
        FieldErrors.FirstOrDefault(e => string.Equals(e.Key, field, StringComparison.OrdinalIgnoreCase)).Value?.FirstOrDefault();
}
