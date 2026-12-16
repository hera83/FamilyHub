using System.Net;
using System.Net.Http.Headers;

namespace web.Services.Dexcom;

/// <summary>The HTTP client for the glucose API with the address, the timeout and the key the call needs.</summary>
public class DexcomHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "Dexcom";
    public const string ApiKeyHeader = "x-api-key";

    /// <param name="timeoutFactor">Creating a member may take longer than ordinary calls: the API logs in at Dexcom first.</param>
    public HttpClient Create(DexcomSettings settings, DexcomKey key, int timeoutFactor = 1)
    {
        var value = key == DexcomKey.Family ? settings.ApiKey : string.Empty;
        if (!settings.TryGetBaseUri(out var baseUri) || (key == DexcomKey.Family && value.Length == 0))
        {
            // Dexcom:BaseUrl or Dexcom:ApiKey is missing. The message is the family's, the keys are in Documents/Dexcom.md.
            throw new DexcomException(HttpStatusCode.InternalServerError, DexcomProblem.NotConfigured, "Blodsukker er ikke sat op endnu.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = baseUri;
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds * Math.Max(1, timeoutFactor));
        if (value.Length > 0)
        {
            client.DefaultRequestHeaders.Add(ApiKeyHeader, value);
        }

        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
