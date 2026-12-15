using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using web.Services.RecipeBook.Dtos.Errors;
using web.Services.RecipeBook.Interfaces;

namespace web.Services.RecipeBook;

/// <summary>
/// The family's recipe book ("Mors Opskrifter"): recipes (<c>RecipeBookService.Recipes.cs</c>), photos (<c>.Images.cs</c>),
/// categories (<c>.Categories.cs</c>) and lookups (<c>.Lookups.cs</c>). Plain HTTP and JSON. Every failure becomes a
/// <see cref="RecipeBookException"/>. The service does not log: the manager does.
/// </summary>
public partial class RecipeBookService(
    IRecipeBookConfigurationProvider configurationProvider,
    RecipeBookHttpClientFactory httpClientFactory) : IRecipeBookService
{
    // The recipe book uses camelCase and leaves null out.
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).IsConfigured;

    private Task<T> GetAsync<T>(string endpoint, CancellationToken cancellationToken)
        where T : class =>
        RequiredAsync(SendAsync<T>(HttpMethod.Get, endpoint, null, allowEmpty: false, cancellationToken));

    /// <summary>A GET for one thing: null when the recipe book answers 404.</summary>
    private async Task<T?> GetOrNullAsync<T>(string endpoint, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await GetAsync<T>(endpoint, cancellationToken);
        }
        catch (RecipeBookException ex) when (ex.Problem == RecipeBookProblem.NotFound)
        {
            return null;
        }
    }

    private Task<T> SendJsonAsync<TRequest, T>(HttpMethod method, string endpoint, TRequest request, CancellationToken cancellationToken)
        where T : class =>
        RequiredAsync(SendAsync<T>(method, endpoint, JsonContent(request), allowEmpty: false, cancellationToken));

    /// <summary>A PUT whose answer has no documented body: an empty or different answer gives null, and the caller fetches instead.</summary>
    private Task<T?> SendJsonOrEmptyAsync<TRequest, T>(HttpMethod method, string endpoint, TRequest request, CancellationToken cancellationToken)
        where T : class =>
        SendAsync<T>(method, endpoint, JsonContent(request), allowEmpty: true, cancellationToken);

    private Task DeleteAsync(string endpoint, CancellationToken cancellationToken) =>
        SendAsync<object>(HttpMethod.Delete, endpoint, null, allowEmpty: true, cancellationToken);

    /// <param name="allowEmpty">The answer's body is optional: empty or unreadable gives null.</param>
    /// <param name="timeoutFactor">Photo uploads may take longer.</param>
    private async Task<T?> SendAsync<T>(
        HttpMethod method, string endpoint, HttpContent? content, bool allowEmpty, CancellationToken cancellationToken, int timeoutFactor = 1)
        where T : class
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        using var client = httpClientFactory.Create(settings, timeoutFactor);
        using var message = new HttpRequestMessage(method, endpoint) { Content = content };
        using var response = await SendAsync(client, message, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return typeof(T) == typeof(object) ? null : await ReadJsonAsync<T>(response, endpoint, allowEmpty, cancellationToken);
    }

    // Every call goes through here, so network errors and timeouts become 502/504 (services.md rule 15).
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new RecipeBookException(HttpStatusCode.BadGateway, RecipeBookProblem.Offline, OfflineMessage, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // RecipeBook:RequestTimeoutSeconds decides how long a call may take.
            throw new RecipeBookException(HttpStatusCode.GatewayTimeout, RecipeBookProblem.Offline, OfflineMessage, innerException: ex);
        }
    }

    private static async Task<T?> ReadJsonAsync<T>(HttpResponseMessage response, string endpoint, bool allowEmpty, CancellationToken cancellationToken)
        where T : class
    {
        var payload = response.StatusCode == HttpStatusCode.NoContent ? string.Empty : await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            if (string.IsNullOrWhiteSpace(payload))
            {
                throw new JsonException("Svaret var tomt.");
            }

            return JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("Svaret var null.");
        }
        catch (JsonException) when (allowEmpty)
        {
            // The call succeeded; the answer just isn't the shape hoped for.
            return null;
        }
        catch (JsonException ex)
        {
            // The family sees the message. The endpoint and the type are in the inner exception, which the manager logs.
            var inner = new JsonException($"Uventet svar fra opskriftsbogen på {EndpointPath(endpoint)}: kunne ikke læses som {typeof(T).Name}. {ex.Message}", ex);
            throw new RecipeBookException(HttpStatusCode.BadGateway, RecipeBookProblem.Failed, "Opskriftsbogen svarede med noget uventet.",
                response.StatusCode, innerException: inner);
        }
    }

    // The recipe book's errors are ProblemDetails. 401 is about the app's own key, so it is not passed on as 401.
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        ErrorResponseDto? error = null;
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                error = JsonSerializer.Deserialize<ErrorResponseDto>(raw, JsonOptions);
            }
            catch (JsonException)
            {
                // Not ProblemDetails (e.g. an HTML page from a proxy). The status code decides.
            }
        }

        throw ToException(response.StatusCode, error);
    }

    /// <summary>A failed answer as an exception with a short Danish message (the recipe book's own detail when it has one).</summary>
    internal static RecipeBookException ToException(HttpStatusCode status, ErrorResponseDto? error)
    {
        var detail = string.IsNullOrWhiteSpace(error?.Detail) ? null : error.Detail.Trim();
        return status switch
        {
            HttpStatusCode.Unauthorized => new(HttpStatusCode.BadGateway, RecipeBookProblem.Unauthorized, "Opskriftsbogen afviste nøglen.", status),
            HttpStatusCode.Forbidden => new(HttpStatusCode.Forbidden, RecipeBookProblem.Unauthorized, "Opskriftsbogen afviste nøglen.", status),
            HttpStatusCode.NotFound => NotFound(),
            HttpStatusCode.Conflict => new(status, RecipeBookProblem.Conflict, detail ?? "Findes allerede i opskriftsbogen.", status),
            HttpStatusCode.RequestEntityTooLarge => new(status, RecipeBookProblem.Invalid, "Billedet må højst fylde 10 MB.", status),
            HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity =>
                new(status, RecipeBookProblem.Invalid, detail ?? "Opskriftsbogen afviste oplysningerne.", status, error?.Errors),
            _ => new(status, RecipeBookProblem.Failed, "Opskriftsbogen svarede med en fejl.", status),
        };
    }

    internal static RecipeBookException NotFound() =>
        new(HttpStatusCode.NotFound, RecipeBookProblem.NotFound, "Findes ikke længere i opskriftsbogen.", HttpStatusCode.NotFound);

    private const string OfflineMessage = "Opskriftsbogen kan ikke nås lige nu.";

    private static async Task<T> RequiredAsync<T>(Task<T?> call)
        where T : class =>
        await call ?? throw new InvalidOperationException("A required answer was empty.");

    private static StringContent JsonContent<TRequest>(TRequest request) =>
        new(JsonSerializer.Serialize(request, JsonOptions), System.Text.Encoding.UTF8, "application/json");

    private static string EndpointPath(string endpoint) => endpoint.Split('?')[0];

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
