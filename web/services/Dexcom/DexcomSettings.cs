namespace web.Services.Dexcom;

/// <summary>Where the family's glucose API (Dexcom v2) lives, its keys, which family member to show and how long a call may take.</summary>
public class DexcomSettings
{
    /// <summary>The API's root before <c>/api</c>, e.g. <c>https://dexcom-v2.appcore.cc</c>. Empty = not set up.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The family's key (a standard key, <c>ak_…</c>), sent as <c>x-api-key</c> to <c>Family</c> and <c>Follow</c>. Empty = not set up.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The API's master key, sent only to <c>Keys</c> and <c>Logs</c>. Empty = those calls are not set up. The app itself never needs it.</summary>
    public string MasterKey { get; set; } = string.Empty;

    /// <summary>The family member whose readings the app shows, by name (case ignored). Empty = the only member.</summary>
    public string MemberName { get; set; } = string.Empty;

    /// <summary>Seconds before a single call gives up. A month of readings is about 8,600 readings.</summary>
    public int RequestTimeoutSeconds { get; set; } = DexcomConfigurationProvider.DefaultRequestTimeoutSeconds;

    /// <summary>The family's key and a valid address are there: the app can fetch readings.</summary>
    public bool IsConfigured => ApiKey.Length > 0 && TryGetBaseUri(out _);

    /// <summary>The base address with a trailing slash, so relative paths ("api/Family/GetAll") are appended, not replaced.</summary>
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
