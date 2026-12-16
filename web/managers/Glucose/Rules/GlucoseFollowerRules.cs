using web.Managers.Glucose.Dtos;

namespace web.Managers.Glucose.Rules;

/// <summary>
/// Who follows a member on Dexcom, in Danish: the Dexcom page lists the names, the screen saver shows the count. Only the
/// followers Dexcom sends data to are counted; invitations that are not accepted and followers turned off are named on their own.
/// Pure functions – unit-tested.
/// </summary>
public static class GlucoseFollowerRules
{
    /// <summary>The followers Dexcom sends the member's glucose to.</summary>
    public static int FollowingCount(IReadOnlyList<GlucoseFollower> followers) =>
        followers.Count(f => f.State == GlucoseFollowerState.Following);

    /// <summary>"Følges af Mor, Far og Mormor", or "Ingen følger Emma på Dexcom".</summary>
    public static string FollowedByText(IReadOnlyList<GlucoseFollower> followers, string memberName) =>
        Names(followers, GlucoseFollowerState.Following) is { Count: > 0 } names
            ? $"Følges af {JoinNames(names)}"
            : $"Ingen følger {memberName} på Dexcom";

    /// <summary>
    /// "Faster er inviteret · Invitationen til Onkel er udløbet · Morfar er slået fra" – only the parts there are,
    /// or null when every follower gets data.
    /// </summary>
    public static string? OthersText(IReadOnlyList<GlucoseFollower> followers)
    {
        var parts = new List<string>();
        if (Names(followers, GlucoseFollowerState.Invited) is { Count: > 0 } invited)
        {
            parts.Add($"{JoinNames(invited)} er inviteret");
        }

        if (Names(followers, GlucoseFollowerState.InviteExpired) is { Count: > 0 } expired)
        {
            parts.Add(expired.Count == 1
                ? $"Invitationen til {expired[0]} er udløbet"
                : $"Invitationerne til {JoinNames(expired)} er udløbet");
        }

        if (Names(followers, GlucoseFollowerState.Off) is { Count: > 0 } off)
        {
            parts.Add($"{JoinNames(off)} er slået fra");
        }

        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    /// <summary>What a screen reader says for the count in the screen saver: "3 følgere på Dexcom".</summary>
    public static string CountLabel(int count) => count switch
    {
        0 => "Ingen følgere på Dexcom",
        1 => "1 følger på Dexcom",
        _ => $"{count} følgere på Dexcom",
    };

    /// <summary>"Mor", "Mor og Far", "Mor, Far og Mormor".</summary>
    public static string JoinNames(IReadOnlyList<string> names) => names switch
    {
        [] => string.Empty,
        [var only] => only,
        _ => $"{string.Join(", ", names.Take(names.Count - 1))} og {names[^1]}",
    };

    private static List<string> Names(IReadOnlyList<GlucoseFollower> followers, GlucoseFollowerState state) =>
        [.. followers.Where(f => f.State == state).Select(f => f.Name)];
}
