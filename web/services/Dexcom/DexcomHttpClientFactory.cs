using System.Net;
using System.Net.Http.Headers;

namespace web.Services.Dexcom;

/// <summary>The HTTP client for the glucose API with the address, the timeout and the key the call needs.</summary>
public class DexcomHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "Dexcom";
    public const string ApiKeyHeader = "x-api-key";

    public HttpClient Create(DexcomSettings settings, DexcomKey key)
    {
        var value = key switch
        {
            DexcomKey.Family => settings.ApiKey,
            DexcomKey.Master => settings.MasterKey,
            _ => string.Empty,
        };

        if (!settings.TryGetBaseUri(out var baseUri) || (key == DexcomKey.Family && value.Length == 0))
        {
            // Dexcom:BaseUrl or Dexcom:ApiKey is missing. The message is the family's, the keys are in Documents/Dexcom.md.
            throw new DexcomException(HttpStatusCode.InternalServerError, DexcomProblem.NotConfigured, "Blodsukker er ikke sat op endnu.");
        }

        if (key == DexcomKey.Master && value.Length == 0)
        {
            // Dexcom:MasterKey is missing: only Keys and Logs need it.
            throw new DexcomException(HttpStatusCode.InternalServerError, DexcomProblem.NotConfigured, "Administrationen af blodsukker-API'et er ikke sat op.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = baseUri;
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);
        if (value.Length > 0)
        {
            client.DefaultRequestHeaders.Add(ApiKeyHeader, value);
        }

        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
