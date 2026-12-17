using System.Globalization;

namespace web.Managers.Recipes.Rules;

/// <summary>
/// The <c>Mambeno</c> section as the manager uses it: whether the inspiration is set up and how long a call may take. Read on every
/// call, so a new key works without a restart. The Mambeno client reads the address and the key itself (services/Mambeno).
/// </summary>
public sealed record MambenoSetup
{
    public const string Section = "Mambeno";

    /// <summary>A full page of 200 recipes is about 750 KB.</summary>
    public const int DefaultRequestTimeoutSeconds = 20;

    /// <summary>Both the key and a valid address are there.</summary>
    public bool IsConfigured { get; init; }

    /// <summary>How long one call may take (<c>Mambeno:RequestTimeoutSeconds</c>).</summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(DefaultRequestTimeoutSeconds);

    public static MambenoSetup From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(Section);
        return new MambenoSetup
        {
            IsConfigured = !string.IsNullOrWhiteSpace(section["ApiKey"]) && TryGetBaseUri(section["BaseUrl"], out _),
            RequestTimeout = TimeSpan.FromSeconds(
                int.TryParse(section["RequestTimeoutSeconds"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds > 0
                    ? seconds
                    : DefaultRequestTimeoutSeconds),
        };
    }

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
