using System.Globalization;
using web.Managers.PrintJobs.Dtos;

namespace web.Managers.PrintJobs.Rules;

/// <summary>
/// The <c>Print</c> section as the manager uses it: whether printing is set up, the printer and how long a call may take. Read on
/// every call, so a new key works without a restart. The print client reads the address and the key itself (services/Print).
/// </summary>
public sealed record PrintSetup
{
    public const string Section = "Print";
    public const int DefaultRequestTimeoutSeconds = 20;

    /// <summary>Sending a document may take this many times as long as other calls.</summary>
    public const int SubmitTimeoutFactor = 3;

    /// <summary>Both the key and a valid address are there.</summary>
    public bool IsConfigured { get; init; }

    /// <summary>The printer to use (<c>Print:PrinterId</c>). Null = the only printer on the print server.</summary>
    public Guid? PrinterId { get; init; }

    /// <summary>How long one call may take (<c>Print:RequestTimeoutSeconds</c>).</summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(DefaultRequestTimeoutSeconds);

    public TimeSpan SubmitTimeout => RequestTimeout * SubmitTimeoutFactor;

    /// <summary>How long a call may take.</summary>
    public TimeSpan TimeoutFor(PrintCall call) =>
        call == PrintCall.Submit ? SubmitTimeout : RequestTimeout;

    public static PrintSetup From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(Section);
        return new PrintSetup
        {
            IsConfigured = !string.IsNullOrWhiteSpace(section["ApiKey"]) && TryGetBaseUri(section["BaseUrl"], out _),

            // A wrong value stops the app at start (Program.cs), so here it can only be empty or a valid id.
            PrinterId = TryParsePrinterId(section["PrinterId"], out var printerId) ? printerId : null,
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

    /// <summary>Empty, or the printer's id (a GUID) on the print server. Also used by the check at start-up.</summary>
    public static bool TryParsePrinterId(string? text, out Guid? printerId)
    {
        printerId = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (Guid.TryParse(text.Trim(), out var id) && id != Guid.Empty)
        {
            printerId = id;
            return true;
        }

        return false;
    }
}
