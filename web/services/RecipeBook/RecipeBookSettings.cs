namespace web.Services.RecipeBook;

/// <summary>Where the family's recipe book ("Mors Opskrifter") lives, its key and how long a call may take.</summary>
public class RecipeBookSettings
{
    /// <summary>The API root including the version, e.g. <c>https://opskriftsbog.ramskov.pro/api/v1</c>.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The shared key sent as <c>X-Api-Key</c>. Empty = not set up yet.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Seconds before a single call gives up (photo uploads get four times as long).</summary>
    public int RequestTimeoutSeconds { get; set; } = RecipeBookConfigurationProvider.DefaultRequestTimeoutSeconds;

    /// <summary>Both the key and a valid address are there.</summary>
    public bool IsConfigured => ApiKey.Length > 0 && TryGetBaseUri(out _);

    /// <summary>The base address with a trailing slash, so relative paths ("recipes/5") are appended, not replaced.</summary>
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
