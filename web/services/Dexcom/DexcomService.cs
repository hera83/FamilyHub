using System.Globalization;
using System.Net;
using System.Text.Json;
using web.Services.Dexcom.Dtos.Dexcom;
using web.Services.Dexcom.Dtos.Errors;
using web.Services.Dexcom.Dtos.Health;
using web.Services.Dexcom.Interfaces;

namespace web.Services.Dexcom;

/// <summary>
/// The family's own API in front of Dexcom (glucose readings every 5 minutes). Only GET calls. Plain HTTP and JSON. Every failure
/// becomes a <see cref="DexcomException"/>. The service does not log: the manager does, and never a reading (health data).
/// </summary>
public class DexcomService(
    IDexcomConfigurationProvider configurationProvider,
    DexcomHttpClientFactory httpClientFactory) : IDexcomService
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private const string OfflineMessage = "Blodsukkermåleren kan ikke nås lige nu.";
    private const string UnreadableMessage = "Blodsukkermåleren svarede med noget uventet.";
    private const string NoDataMessage = "Der er ingen målinger endnu.";

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).IsConfigured;

    public async Task<GlucoseReadingResponseDto> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        const string endpoint = "Dexcom/Latest";
        var reading = await GetAsync<GlucoseReadingResponseDto>(endpoint, Call.Readings, cancellationToken);

        // A reading without time or value cannot be shown: the same as an answer that cannot be read.
        if (reading.Time is null || reading.ValueMmolL is not { } value || !double.IsFinite(value))
        {
            var inner = new JsonException($"Uventet svar fra blodsukker-API'et på {endpoint}: målingen mangler tid eller værdi.");
            throw new DexcomException(HttpStatusCode.BadGateway, DexcomProblem.Failed, UnreadableMessage, HttpStatusCode.OK, innerException: inner);
        }

        return reading;
    }

    public async Task<GlucoseReadingSearchResponseDto> GetReadingsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default)
    {
        if (to < from)
        {
            throw new DexcomException(HttpStatusCode.BadRequest, DexcomProblem.Invalid, "Perioden slutter, før den begynder.");
        }

        return await GetAsync<GlucoseReadingSearchResponseDto>("Dexcom/Readings" + ToQueryString(from, to), Call.Readings, cancellationToken);
    }

    public Task<HealthResponseDto> GetHealthAsync(CancellationToken cancellationToken = default) =>
        GetAsync<HealthResponseDto>("Health", Call.Health, cancellationToken);

    /// <summary>UTC with "Z", so the "+" of an offset never needs escaping in the query string.</summary>
    internal static string ToQueryString(DateTimeOffset from, DateTimeOffset to) =>
        "?From=" + Uri.EscapeDataString(from.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)) +
        "&To=" + Uri.EscapeDataString(to.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));

    /// <summary>A failed answer as an exception with a short Danish message. The API's own detail is English, so it only goes to the log.</summary>
    internal static DexcomException ToException(HttpStatusCode status, ErrorResponseDto? error)
    {
        var detail = error?.Detail?.Trim();
        var upstream = string.IsNullOrEmpty(detail) ? error?.Title?.Trim() : detail;
        DexcomException Fail(HttpStatusCode answer, DexcomProblem problem, string message) =>
            new(answer, problem, message, status, string.IsNullOrEmpty(upstream) ? null : upstream);

        return status switch
        {
            // 401 is about the app's own key (Dexcom:ApiKey), so it is not passed on as 401.
            HttpStatusCode.Unauthorized => Fail(HttpStatusCode.BadGateway, DexcomProblem.Unauthorized, "Blodsukkermåleren afviste nøglen."),
            HttpStatusCode.Forbidden => Fail(HttpStatusCode.Forbidden, DexcomProblem.Unauthorized, "Blodsukkermåleren afviste nøglen."),
            HttpStatusCode.NotFound => Fail(status, DexcomProblem.NoData, NoDataMessage),
            HttpStatusCode.BadRequest => Fail(status, DexcomProblem.Invalid, "Blodsukkermåleren kunne ikke bruge perioden."),
            _ => Fail(status, DexcomProblem.Failed, "Blodsukkermåleren svarede med en fejl."),
        };
    }

    private async Task<T> GetAsync<T>(string endpoint, Call call, CancellationToken cancellationToken)
        where T : class
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        using var client = httpClientFactory.Create(settings);
        using var message = new HttpRequestMessage(HttpMethod.Get, endpoint);
        using var response = await SendAsync(client, message, cancellationToken);

        // The health check answers 503 with the same body when readings have stopped coming.
        if (!(call == Call.Health && response.StatusCode == HttpStatusCode.ServiceUnavailable))
        {
            await EnsureSuccessAsync(response, cancellationToken);
        }

        return await ReadJsonAsync<T>(response, endpoint, cancellationToken);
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
            throw new DexcomException(HttpStatusCode.BadGateway, DexcomProblem.Offline, OfflineMessage, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Dexcom:RequestTimeoutSeconds decides how long a call may take.
            throw new DexcomException(HttpStatusCode.GatewayTimeout, DexcomProblem.Offline, OfflineMessage, innerException: ex);
        }
    }

    // The API's errors are ProblemDetails. The status code decides the message.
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

        // An empty answer (e.g. 204) means that there is nothing to show yet.
        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new DexcomException(HttpStatusCode.NotFound, DexcomProblem.NoData, NoDataMessage, response.StatusCode);
        }

        try
        {
            return JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("Svaret var null.");
        }
        catch (JsonException ex)
        {
            // The family sees the message. The endpoint and the type are in the inner exception, which the manager logs.
            var inner = new JsonException($"Uventet svar fra blodsukker-API'et på {endpoint.Split('?')[0]}: kunne ikke læses som {typeof(T).Name}. {ex.Message}", ex);
            throw new DexcomException(HttpStatusCode.BadGateway, DexcomProblem.Failed, UnreadableMessage, response.StatusCode, innerException: inner);
        }
    }

    /// <summary>Which call it is: only the health check treats 503 as an answer.</summary>
    private enum Call
    {
        Readings,
        Health,
    }
}
