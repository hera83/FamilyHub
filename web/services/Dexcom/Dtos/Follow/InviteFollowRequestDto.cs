namespace web.Services.Dexcom.Dtos.Follow;

/// <summary><c>POST /api/Follow/Invite/{familyMemberId}</c>: a new follower. Dexcom e-mails the invitation at once.</summary>
public sealed record InviteFollowRequestDto
{
    /// <summary>The follower's name in the member's list, e.g. Mormor. Unique on the member's Dexcom account (case ignored).</summary>
    public string ContactName { get; init; } = string.Empty;

    /// <summary>Where Dexcom sends the invitation.</summary>
    public string EmailAddress { get; init; } = string.Empty;

    /// <summary>The name the follower sees the member under, also in the e-mail. Null = the member's name in the family.</summary>
    public string? DisplayName { get; init; }

    /// <summary>The follower's alerts. Null = Dexcom's standard.</summary>
    public FollowAlertsDto? Alerts { get; init; }
}
