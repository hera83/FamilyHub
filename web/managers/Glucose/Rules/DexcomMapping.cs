using web.Extensions;
using web.Managers.Glucose.Dtos;
using web.Services.Dexcom.Dtos.Family;
using web.Services.Dexcom.Dtos.Follow;

namespace web.Managers.Glucose.Rules;

/// <summary>Translation from the glucose API's answers to the app's members, readings and followers. Pure functions – unit-tested.</summary>
public static class DexcomMapping
{
    /// <summary>The member status for a member whose Dexcom login is refused.</summary>
    public const string PassiveStatus = "Passive";

    /// <summary>Dexcom's state for an invitation that is not accepted yet.</summary>
    public const int InvitedState = 2;

    /// <summary>The name of a follower that has neither a name in the member's list nor a name of its own.</summary>
    public const string UnnamedFollower = "Uden navn";

    private static readonly StringComparer NameOrder = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);

    /// <summary>The family's members sorted by name (Danish order), so the tabs and the settings page keep the same order.</summary>
    public static IReadOnlyList<GlucoseMember> ToMembers(IReadOnlyList<GetAllFamilyResponseDto> members) =>
        [.. members.Where(m => m.Id != Guid.Empty).DistinctBy(m => m.Id).Select(ToMember).OrderBy(m => m.Name, NameOrder).ThenBy(m => m.Id)];

    public static GlucoseMember ToMember(GetAllFamilyResponseDto member) => new()
    {
        Id = member.Id,
        Name = member.Name.Trim(),
        LoginRejected = IsPassive(member.Status),
    };

    /// <summary>The member the glucose API just created.</summary>
    public static GlucoseMember ToMember(CreateFamilyResponseDto member) => new()
    {
        Id = member.Id,
        Name = member.Name.Trim(),
        LoginRejected = IsPassive(member.Status),
    };

    /// <summary>The members with <paramref name="member"/> added (or replaced, by id), in the same order as <see cref="ToMembers"/>.</summary>
    public static IReadOnlyList<GlucoseMember> WithMember(IReadOnlyList<GlucoseMember> members, GlucoseMember member) =>
        [.. members.Where(m => m.Id != member.Id).Append(member).OrderBy(m => m.Name, NameOrder).ThenBy(m => m.Id)];

    /// <summary>Dexcom refuses the member's login, so no new readings arrive until the login is updated.</summary>
    public static bool IsPassive(GetAllFamilyResponseDto member) => IsPassive(member.Status);

    private static bool IsPassive(string status) =>
        string.Equals(status.Trim(), PassiveStatus, StringComparison.OrdinalIgnoreCase);

    /// <summary>The readings, oldest first. A reading without time or value is skipped rather than failing the whole period.</summary>
    public static IReadOnlyList<GlucoseReading> ToReadings(GetValuesFamilyResponseDto response) =>
        [.. (response.Items ?? []).Select(ToReading).OfType<GlucoseReading>().OrderBy(r => r.Time)];

    /// <summary>A reading, or null when the time or the value is missing.</summary>
    public static GlucoseReading? ToReading(GlucoseValueDto? dto) =>
        dto is { TimestampUtc: { } time, Value: { } value } && double.IsFinite(value)
            ? new GlucoseReading { Time = time, MmolL = value, Trend = ToTrend(dto.Trend) }
            : null;

    /// <summary>Dexcom's trend name ("FortyFiveDown"), case ignored. Numbers and unknown names (also "None") are <see cref="GlucoseTrend.Unknown"/>.</summary>
    public static GlucoseTrend ToTrend(string? trend) =>
        Enum.TryParse<GlucoseTrend>(trend?.Trim(), ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) && !int.TryParse(trend, out _)
            ? parsed
            : GlucoseTrend.Unknown;

    /// <summary>
    /// The followers and invitations on a member's Dexcom account, sorted by name (Danish order). An invitation whose expiry has
    /// passed at <paramref name="now"/> is <see cref="GlucoseFollowerState.InviteExpired"/>.
    /// </summary>
    public static IReadOnlyList<GlucoseFollower> ToFollowers(IReadOnlyList<GetFollowersFollowResponseDto> followers, DateTimeOffset now) =>
        [.. followers.Select(f => ToFollower(f, now)).OrderBy(f => f.Name, NameOrder).ThenBy(f => f.State)];

    /// <summary>
    /// The name the member gave the follower in the Dexcom app, otherwise the follower's own. Dexcom sends data only to a follower
    /// that is enabled; one that is not is an invitation (state 2) or turned off.
    /// </summary>
    public static GlucoseFollower ToFollower(GetFollowersFollowResponseDto follower, DateTimeOffset now) => new()
    {
        Name = follower.ContactName.Trim() is { Length: > 0 } contactName ? contactName
            : follower.DisplayName.Trim() is { Length: > 0 } displayName ? displayName
            : UnnamedFollower,
        State = follower switch
        {
            { IsEnabled: true } => GlucoseFollowerState.Following,
            { State: InvitedState, InviteExpiresAtUtc: { } expires } when expires <= now => GlucoseFollowerState.InviteExpired,
            { State: InvitedState } => GlucoseFollowerState.Invited,
            _ => GlucoseFollowerState.Off,
        },
    };
}
