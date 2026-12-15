using System.Net;
using System.Net.Http.Headers;

namespace web.Services.Mambeno;

/// <summary>The HTTP client for the Mambeno API with the address, the timeout and the key from the settings.</summary>
public class MambenoHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "Mambeno";
    public const string ApiKeyHeader = "x-api-key";

    public HttpClient Create(MambenoSettings settings)
    {
        if (!settings.IsConfigured || !settings.TryGetBaseUri(out var baseUri))
        {
            // Mambeno:ApiKey or Mambeno:BaseUrl is missing. The message is the family's, the keys are in Documents/Mambeno.md.
            throw new MambenoException(HttpStatusCode.InternalServerError, MambenoProblem.NotConfigured, "Mambeno er ikke sat op endnu.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = baseUri;
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
        client.DefaultRequestHeaders.Add(ApiKeyHeader, settings.ApiKey);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
