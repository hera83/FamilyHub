using System.Net;
using System.Net.Http.Headers;

namespace web.Services.RecipeBook;

/// <summary>The HTTP client for the recipe book with the address, the timeout and the key from the settings.</summary>
public class RecipeBookHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "RecipeBook";
    public const string ApiKeyHeader = "X-Api-Key";

    /// <param name="timeoutFactor">Photo uploads may take longer than ordinary calls.</param>
    public HttpClient Create(RecipeBookSettings settings, int timeoutFactor = 1)
    {
        if (!settings.IsConfigured || !settings.TryGetBaseUri(out var baseUri))
        {
            // RecipeBook:ApiKey or RecipeBook:BaseUrl is missing. The message is the family's, the keys are in Documents/RecipeBook.md.
            throw new RecipeBookException(HttpStatusCode.InternalServerError, RecipeBookProblem.NotConfigured, "Opskriftsbogen er ikke sat op endnu.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = baseUri;
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds * Math.Max(1, timeoutFactor));
        client.DefaultRequestHeaders.Add(ApiKeyHeader, settings.ApiKey);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
