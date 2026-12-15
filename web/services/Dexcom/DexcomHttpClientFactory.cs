using System.Net;
using System.Net.Http.Headers;

namespace web.Services.Dexcom;

/// <summary>The HTTP client for the glucose API with the address, the timeout and the key from the settings.</summary>
public class DexcomHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "Dexcom";
    public const string ApiKeyHeader = "x-api-key";

    public HttpClient Create(DexcomSettings settings)
    {
        if (!settings.IsConfigured || !settings.TryGetBaseUri(out var baseUri))
        {
            // Dexcom:ApiKey or Dexcom:BaseUrl is missing. The message is the family's, the keys are in Documents/Dexcom.md.
            throw new DexcomException(HttpStatusCode.InternalServerError, DexcomProblem.NotConfigured, "Blodsukker er ikke sat op endnu.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = baseUri;
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
        client.DefaultRequestHeaders.Add(ApiKeyHeader, settings.ApiKey);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
