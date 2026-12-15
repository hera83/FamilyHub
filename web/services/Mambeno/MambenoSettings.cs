namespace web.Services.Mambeno;

/// <summary>Where the family's Mambeno API lives, its key and how long a call may take.</summary>
public class MambenoSettings
{
    /// <summary>The API's root, e.g. <c>https://mambeno.appcore.cc</c>. Empty = not set up.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The key sent as <c>x-api-key</c>: a standard key (<c>ak_…</c>), never the API's master key. Empty = not set up.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Seconds before a single call gives up. A full page of 200 recipes is about 750 KB.</summary>
    public int RequestTimeoutSeconds { get; set; } = MambenoConfigurationProvider.DefaultRequestTimeoutSeconds;

    /// <summary>Both the key and a valid address are there.</summary>
    public bool IsConfigured => ApiKey.Length > 0 && TryGetBaseUri(out _);

    /// <summary>The base address with a trailing slash, so relative paths ("api/v1/recipes") are appended, not replaced.</summary>
    public bool TryGetBaseUri(out Uri baseUri) => TryGetBaseUri(BaseUrl, out baseUri);

    /// <summary>An http(s) address with a trailing slash. Also used by the check at start-up.</summary>
    public static bool TryGetBaseUri(string? baseUrl, out Uri baseUri)
    {
        var text = (baseUrl ?? string.Empty).Trim();
        if (text.Length > 0 && Uri.TryCreate(text.EndsWith('/') ? text : text + "/", UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
        {
            baseUri = uri;
            return true;
        }

        baseUri = null!;
        return false;
    }
}
