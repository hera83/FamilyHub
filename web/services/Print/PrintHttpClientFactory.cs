using System.Net;
using System.Net.Http.Headers;

namespace web.Services.Print;

/// <summary>The HTTP client for the print server with the address, the timeout and the key from the settings.</summary>
public class PrintHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public const string HttpClientName = "Print";
    public const string ApiKeyHeader = "x-api-key";

    /// <param name="timeoutFactor">Sending a document may take longer than ordinary calls.</param>
    public HttpClient Create(PrintSettings settings, int timeoutFactor = 1)
    {
        if (!settings.IsConfigured || !settings.TryGetBaseUri(out var baseUri))
        {
            // Print:ApiKey or Print:BaseUrl is missing. The message is the family's, the keys are in Documents/Print.md.
            throw new PrintException(HttpStatusCode.InternalServerError, PrintProblem.NotConfigured, "Printeren er ikke sat op endnu.");
        }

        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress = baseUri;
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds * Math.Max(1, timeoutFactor));
        client.DefaultRequestHeaders.Add(ApiKeyHeader, settings.ApiKey);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
