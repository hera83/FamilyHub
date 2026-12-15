namespace web.Services.Print;

/// <summary>Where the family's print server (Print API) lives, its key, the printer to use and how long a call may take.</summary>
public class PrintSettings
{
    /// <summary>The Print API's root, e.g. <c>http://homelab.local:8080</c>. Empty = printing not set up.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The key sent as <c>x-api-key</c>: a standard key (<c>ak_…</c>, may only print), never the print server's master key. Empty = not set up.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>The printer to use. Null = the only printer on the print server.</summary>
    public int? PrinterId { get; set; }

    /// <summary>Seconds before a single call gives up (sending a document gets three times as long).</summary>
    public int RequestTimeoutSeconds { get; set; } = PrintConfigurationProvider.DefaultRequestTimeoutSeconds;

    /// <summary>Both the key and a valid address are there.</summary>
    public bool IsConfigured => ApiKey.Length > 0 && TryGetBaseUri(out _);

    /// <summary>The base address with a trailing slash, so relative paths ("Print/Submit") are appended, not replaced.</summary>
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

    /// <summary>Empty, or a whole number above 0. Also used by the check at start-up.</summary>
    public static bool TryParsePrinterId(string? text, out int? printerId)
    {
        printerId = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (int.TryParse(text.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id) && id > 0)
        {
            printerId = id;
            return true;
        }

        return false;
    }
}
