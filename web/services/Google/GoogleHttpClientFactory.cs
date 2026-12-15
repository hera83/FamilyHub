using System.Net;

namespace web.Services.Google;

/// <summary>
/// The HTTP client for Google with the Calendar API as base address and the timeout from the settings.
/// The access token is not set here: every Google account has its own, so it is sent with each call.
/// </summary>
public class GoogleHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "Google";

    public HttpClient Create(GoogleSettings settings)
    {
        if (!settings.IsConfigured)
        {
            throw new GoogleException(HttpStatusCode.InternalServerError, GoogleErrorKind.NotConfigured,
                "Google:ClientId og Google:ClientSecret (eller Google:KeyFile) er ikke sat.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = new Uri(GoogleSettings.CalendarApiBaseUrl, UriKind.Absolute);
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
        return client;
    }
}
