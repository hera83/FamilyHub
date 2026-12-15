using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace web.Managers.SchoolCalendars.Rules;

/// <summary>
/// The schedules' calendar links – pure functions with tests. A link holds a private key: the screen shows only its host,
/// and the cache keeps only a fingerprint.
/// </summary>
public static partial class SchoolCalendarLinks
{
    /// <summary>"www.moodle.aau.dk" – what the screen shows instead of the private link.</summary>
    public static string HostOf(string url) => TryNormalize(url, out var uri) ? uri.Host : "kalender-linket";

    /// <summary>
    /// webcal:// becomes https://; only http(s) is fetched. A Moodle export of one week or month is fetched as "Seneste og
    /// næste 60 dage": a fixed period never reaches next week, and AAU's Moodle gives last week for "Denne uge".
    /// </summary>
    public static bool TryNormalize(string? url, out Uri uri)
    {
        uri = null!;
        var text = url?.Trim() ?? "";
        if (text.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase))
        {
            text = "https://" + text["webcal://".Length..];
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var parsed) || parsed.Scheme is not ("http" or "https"))
        {
            return false;
        }

        uri = parsed.AbsolutePath.EndsWith("/calendar/export_execute.php", StringComparison.OrdinalIgnoreCase)
            ? new Uri(MoodleFixedPeriod().Replace(parsed.AbsoluteUri, "recentupcoming"))
            : parsed;
        return true;
    }

    /// <summary>
    /// Which address the lessons came from – a fingerprint, so the private link is not written to the cache. When it changes
    /// (a new link, or an old link now fetched differently), the next fetch is a new starting point, not a list of changes.
    /// </summary>
    public static string? SourceOf(string? url) => TryNormalize(url, out var uri)
        ? Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(uri.AbsoluteUri)))[..16]
        : null;

    [GeneratedRegex(@"(?<=[?&]preset_time=)(weeknow|weeknext|monthnow)(?=&|#|$)", RegexOptions.IgnoreCase)]
    private static partial Regex MoodleFixedPeriod();
}
