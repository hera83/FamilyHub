using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using web.Services.Print.Dtos.Errors;
using web.Services.Print.Interfaces;

namespace web.Services.Print;

/// <summary>
/// The family's print server (Print API): the health check (<c>PrintService.Health.cs</c>) and print jobs (<c>.Print.cs</c>).
/// Plain HTTP and JSON. Every failure becomes a <see cref="PrintException"/>. The service does not log: the manager does.
/// </summary>
public partial class PrintService(
    IPrintConfigurationProvider configurationProvider,
    PrintHttpClientFactory httpClientFactory) : IPrintService
{
    // The print server uses camelCase and leaves null out.
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private const string OfflineMessage = "Printserveren kan ikke nås lige nu.";

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).IsConfigured;

    public async Task<int?> GetConfiguredPrinterIdAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).PrinterId;

    /// <summary>Which call it is: a 404 or 409 means different things for a printer and a job.</summary>
    internal enum Call
    {
        Health,
        Submit,
        Job,
        Cancel,
    }

    /// <param name="timeoutFactor">Sending a document may take longer.</param>
    private async Task<T> SendAsync<T>(HttpMethod method, string endpoint, object? body, Call call, CancellationToken cancellationToken, int timeoutFactor = 1)
        where T : class
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        using var client = httpClientFactory.Create(settings, timeoutFactor);
        using var message = new HttpRequestMessage(method, endpoint)
        {
            Content = body is null ? null : new StringContent(JsonSerializer.Serialize(body, body.GetType(), JsonOptions), Encoding.UTF8, "application/json"),
        };
        using var response = await SendAsync(client, message, cancellationToken);

        // The health check answers 503 with the same body when no printer is online.
        if (!(call == Call.Health && response.StatusCode == HttpStatusCode.ServiceUnavailable))
        {
            await EnsureSuccessAsync(response, call, cancellationToken);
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
            throw new PrintException(HttpStatusCode.BadGateway, PrintProblem.Offline, OfflineMessage, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Print:RequestTimeoutSeconds decides how long a call may take.
            throw new PrintException(HttpStatusCode.GatewayTimeout, PrintProblem.Offline, OfflineMessage, innerException: ex);
        }
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response, string endpoint, CancellationToken cancellationToken)
        where T : class
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            if (string.IsNullOrWhiteSpace(payload))
            {
                throw new JsonException("Svaret var tomt.");
            }

            return JsonSerializer.Deserialize<T>(payload, JsonOptions) ?? throw new JsonException("Svaret var null.");
        }
        catch (JsonException ex)
        {
            // The family sees the message. The endpoint and the type are in the inner exception, which the manager logs.
            var inner = new JsonException($"Uventet svar fra printserveren på {EndpointPath(endpoint)}: kunne ikke læses som {typeof(T).Name}. {ex.Message}", ex);
            throw new PrintException(HttpStatusCode.BadGateway, PrintProblem.Failed, "Printserveren svarede med noget uventet.",
                response.StatusCode, innerException: inner);
        }
    }

    // The print server's errors are ProblemDetails. 401 is about the app's own key, so it is not passed on as 401.
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, Call call, CancellationToken cancellationToken)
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

        throw ToException(response.StatusCode, error, call);
    }

    /// <summary>A failed answer as an exception with a short Danish message. The print server's own detail is English, so it only goes to the log.</summary>
    internal static PrintException ToException(HttpStatusCode status, ErrorResponseDto? error, Call call)
    {
        var detail = error?.Detail?.Trim() ?? string.Empty;
        var upstream = detail.Length > 0 ? detail : null;
        PrintException Fail(HttpStatusCode answer, PrintProblem problem, string message) => new(answer, problem, message, status, upstream);

        return status switch
        {
            HttpStatusCode.Unauthorized => Fail(HttpStatusCode.BadGateway, PrintProblem.Unauthorized, "Printserveren afviste nøglen."),
            HttpStatusCode.Forbidden => Fail(HttpStatusCode.Forbidden, PrintProblem.Unauthorized, "Printserveren afviste nøglen."),
            HttpStatusCode.NotFound when call == Call.Submit => Fail(status, PrintProblem.NotFound, "Printeren findes ikke på printserveren."),
            HttpStatusCode.NotFound => Fail(status, PrintProblem.NotFound, "Udskriften findes ikke længere."),
            HttpStatusCode.Conflict when call == Call.Submit => Fail(status, PrintProblem.Conflict, "Printeren er slået fra på printserveren."),
            HttpStatusCode.Conflict when detail.Contains("being sent", StringComparison.OrdinalIgnoreCase) =>
                Fail(status, PrintProblem.Conflict, "Udskriften sendes til printeren lige nu. Prøv igen om lidt."),
            HttpStatusCode.Conflict => Fail(status, PrintProblem.Conflict, "Udskriften er allerede færdig."),
            HttpStatusCode.UnprocessableEntity when detail.Contains("two-sided", StringComparison.OrdinalIgnoreCase) =>
                Fail(status, PrintProblem.Invalid, "Printeren kan ikke udskrive på begge sider."),
            HttpStatusCode.BadRequest when detail.StartsWith("pages", StringComparison.OrdinalIgnoreCase) =>
                Fail(status, PrintProblem.Invalid, "Siderne findes ikke i dokumentet."),
            HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity or HttpStatusCode.RequestEntityTooLarge =>
                Fail(status, PrintProblem.Invalid, "Printeren kan ikke udskrive dokumentet."),
            HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout =>
                Fail(status, PrintProblem.PrinterUnavailable, "Printeren svarer ikke."),
            _ => Fail(status, PrintProblem.Failed, "Printserveren svarede med en fejl."),
        };
    }

    private static string EndpointPath(string endpoint) => endpoint.Split('?')[0];
}
