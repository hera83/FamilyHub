using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using web.Services.Dexcom.Dtos.Errors;
using web.Services.Dexcom.Interfaces;

namespace web.Services.Dexcom;

/// <summary>
/// The family's own API in front of Dexcom (Dexcom v2): family members and their readings (<c>DexcomService.Family.cs</c>),
/// followers (<c>.Follow.cs</c>), the health check (<c>.Health.cs</c>) and the administration with the master key (<c>.Keys.cs</c>,
/// <c>.Logs.cs</c>). Plain HTTP and JSON. Every failure becomes a <see cref="DexcomException"/>. The service does not log: the
/// manager does, and never a reading, a password or a key.
/// </summary>
public partial class DexcomService(
    IDexcomConfigurationProvider configurationProvider,
    DexcomHttpClientFactory httpClientFactory) : IDexcomService
{
    // camelCase, numbers may come as strings, and nulls are sent (UpdateLogin: null AccountName = unchanged).
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private const string OfflineMessage = "Blodsukkermåleren kan ikke nås lige nu.";
    private const string UnreadableMessage = "Blodsukkermåleren svarede med noget uventet.";

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).IsConfigured;

    public async Task<string?> GetConfiguredMemberNameAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).MemberName is { Length: > 0 } name ? name : null;

    /// <summary>UTC with milliseconds and "Z", so the "+" of an offset never needs escaping in the query string.</summary>
    internal static string ToQueryTime(DateTimeOffset time) =>
        time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    /// <summary>The query string with the values that are set, or "" when none is.</summary>
    internal static string ToQueryString(params (string Name, string? Value)[] parameters)
    {
        var set = parameters.Where(p => p.Value is not null).Select(p => p.Name + "=" + Uri.EscapeDataString(p.Value!)).ToList();
        return set.Count == 0 ? string.Empty : "?" + string.Join("&", set);
    }

    /// <summary>A period that ends before it begins is never sent.</summary>
    internal static void EnsurePeriod(DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from is { } start && to is { } end && end < start)
        {
            throw new DexcomException(HttpStatusCode.BadRequest, DexcomProblem.Invalid, "Perioden slutter, før den begynder.");
        }
    }

    /// <summary>A failed answer as an exception with a short Danish message. The API's own detail only goes to the log.</summary>
    internal static DexcomException ToException(HttpStatusCode status, ErrorResponseDto? error)
    {
        var detail = error?.Detail?.Trim();
        var upstream = string.IsNullOrEmpty(detail) ? error?.Title?.Trim() : detail;
        DexcomException Fail(HttpStatusCode answer, DexcomProblem problem, string message) =>
            new(answer, problem, message, status, string.IsNullOrEmpty(upstream) ? null : upstream);

        return status switch
        {
            // 401 is about the app's own key (Dexcom:ApiKey or Dexcom:MasterKey), so it is not passed on as 401.
            HttpStatusCode.Unauthorized => Fail(HttpStatusCode.BadGateway, DexcomProblem.Unauthorized, "Blodsukkermåleren afviste nøglen."),
            HttpStatusCode.Forbidden => Fail(HttpStatusCode.Forbidden, DexcomProblem.Unauthorized, "Blodsukkermåleren afviste nøglen."),
            HttpStatusCode.NotFound => Fail(status, DexcomProblem.NotFound, "Blodsukkermåleren kender ikke det, der blev spurgt efter."),
            HttpStatusCode.BadRequest => Fail(status, DexcomProblem.Invalid, "Blodsukkermåleren kunne ikke bruge oplysningerne."),
            HttpStatusCode.Conflict => Fail(status, DexcomProblem.Conflict, "Navnet er allerede i brug hos blodsukkermåleren."),
            _ => Fail(status, DexcomProblem.Failed, "Blodsukkermåleren svarede med en fejl."),
        };
    }

    /// <summary>A call that answers with JSON.</summary>
    private async Task<T> SendAsync<T>(HttpMethod method, string endpoint, object? body, DexcomKey key, CancellationToken cancellationToken)
        where T : class
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        using var client = httpClientFactory.Create(settings, key);
        using var message = CreateMessage(method, endpoint, body);
        using var response = await SendAsync(client, message, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<T>(response, endpoint, cancellationToken);
    }

    /// <summary>A call that answers 200 without a body (the deletes).</summary>
    private async Task SendWithoutAnswerAsync(HttpMethod method, string endpoint, DexcomKey key, CancellationToken cancellationToken)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        using var client = httpClientFactory.Create(settings, key);
        using var message = CreateMessage(method, endpoint, null);
        using var response = await SendAsync(client, message, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static HttpRequestMessage CreateMessage(HttpMethod method, string endpoint, object? body) =>
        new(method, endpoint)
        {
            Content = body is null ? null : new StringContent(JsonSerializer.Serialize(body, body.GetType(), JsonOptions), Encoding.UTF8, "application/json"),
        };

    // Every call goes through here, so network errors and timeouts become 502/504 (services.md rule 15).
    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage message, CancellationToken cancellationToken)
    {
        try
        {
            return await client.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new DexcomException(HttpStatusCode.BadGateway, DexcomProblem.Offline, OfflineMessage, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Dexcom:RequestTimeoutSeconds decides how long a call may take.
            throw new DexcomException(HttpStatusCode.GatewayTimeout, DexcomProblem.Offline, OfflineMessage, innerException: ex);
        }
    }

    // Only 200 is documented as success. The API's errors are ProblemDetails; the status code decides the message.
    // A redirect is never followed (the key must not go to another host), so it ends here as an error too.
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

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, string endpoint, CancellationToken cancellationToken)
        where T : class
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        var path = endpoint.Split('?')[0];
        try
        {
            return JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("Svaret var null.");
        }
        catch (JsonException ex)
        {
            // The family sees the message. The endpoint and the type are in the inner exception, which the manager logs.
            // JsonException's own text names a path and a position, never a value, so no reading ends up there.
            var inner = new JsonException($"Uventet svar fra blodsukker-API'et på {path}: kunne ikke læses som {TypeName(typeof(T))}. {ex.Message}", ex);
            throw new DexcomException(HttpStatusCode.BadGateway, DexcomProblem.Failed, UnreadableMessage, response.StatusCode, innerException: inner);
        }
    }

    /// <summary>"List&lt;GetAllFamilyResponseDto&gt;" rather than "List`1".</summary>
    private static string TypeName(Type type) => type.IsGenericType
        ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(TypeName))}>"
        : type.Name;
}
