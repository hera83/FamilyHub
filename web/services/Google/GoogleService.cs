using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using web.Services.Google.Dtos.Errors;
using web.Services.Google.Interfaces;

namespace web.Services.Google;

/// <summary>
/// Google: sign-in (<c>GoogleService.OAuth.cs</c>), the calendar list (<c>GoogleService.Calendars.cs</c>) and events
/// (<c>GoogleService.Events.cs</c>). Plain HTTP and JSON, no SDK. Every failure becomes a <see cref="GoogleException"/>.
/// </summary>
public partial class GoogleService(
    IGoogleConfigurationProvider configurationProvider,
    GoogleHttpClientFactory httpClientFactory) : IGoogleService
{
    // The Calendar API uses camelCase.
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default) =>
        (await configurationProvider.GetActiveConfigurationAsync(cancellationToken)).IsConfigured;

    private async Task<(HttpClient Client, GoogleSettings Settings)> CreateClientAsync(CancellationToken cancellationToken)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        return (httpClientFactory.Create(settings), settings);
    }

    private async Task<TResponse> GetAsync<TResponse>(string accessToken, string endpoint, CancellationToken cancellationToken)
    {
        var (client, _) = await CreateClientAsync(cancellationToken);
        using (client)
        {
            using var response = await SendAsync(client, WithToken(new HttpRequestMessage(HttpMethod.Get, endpoint), accessToken), cancellationToken);
            await EnsureSuccessAsync(response, cancellationToken);
            return await ReadJsonAsync<TResponse>(response, cancellationToken);
        }
    }

    private async Task<TResponse> SendJsonAsync<TRequest, TResponse>(
        HttpMethod method, string accessToken, string endpoint, TRequest request, CancellationToken cancellationToken)
    {
        var (client, _) = await CreateClientAsync(cancellationToken);
        using (client)
        {
            var message = WithToken(new HttpRequestMessage(method, endpoint)
            {
                Content = new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json"),
            }, accessToken);
            using var response = await SendAsync(client, message, cancellationToken);
            await EnsureSuccessAsync(response, cancellationToken);
            return await ReadJsonAsync<TResponse>(response, cancellationToken);
        }
    }

    private static HttpRequestMessage WithToken(HttpRequestMessage message, string accessToken)
    {
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return message;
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
            throw new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.Unreachable, $"Kunne ikke forbinde til Google: {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new GoogleException(HttpStatusCode.GatewayTimeout, GoogleErrorKind.Timeout,
                $"Google svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder. Timeout styres af Google:RequestTimeoutSeconds.");
        }
    }

    private static async Task<TResponse> ReadJsonAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            return JsonSerializer.Deserialize<TResponse>(payload, JsonOptions) ?? throw new JsonException("Svaret var tomt.");
        }
        catch (JsonException ex)
        {
            // The path is left out: it holds the calendar id, which is often an e-mail address.
            throw new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.InvalidResponse,
                $"Uventet svar fra Google: kunne ikke læses som {typeof(TResponse).Name}. {ex.Message}");
        }
    }

    // Errors from the Calendar API. 401 is about the account's access token, not about the app's own client.
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = $"Google svarede {(int)response.StatusCode}.";
        try
        {
            if (JsonSerializer.Deserialize<ErrorResponseDto>(raw, JsonOptions)?.Error?.Message is { Length: > 0 } text)
            {
                message = $"Google svarede {(int)response.StatusCode}: {text}";
            }
        }
        catch (JsonException)
        {
            // Not the API's error format. The raw text is not used: it is not meant for people.
        }

        throw response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.AccessTokenRejected,
                "Google afviste kontoens adgangsnøgle.", response.StatusCode),
            HttpStatusCode.Forbidden => new GoogleException(HttpStatusCode.Forbidden, GoogleErrorKind.Rejected,
                $"Google-kontoen har ikke adgang til kalenderen. {message}", response.StatusCode),
            _ => new GoogleException(response.StatusCode, GoogleErrorKind.Rejected, message, response.StatusCode),
        };
    }

    private static string Escape(string value) => Uri.EscapeDataString(value);

    private static string PageParameter(string? pageToken) =>
        string.IsNullOrEmpty(pageToken) ? string.Empty : $"&pageToken={Escape(pageToken)}";
}
