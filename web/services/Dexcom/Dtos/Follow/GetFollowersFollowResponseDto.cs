namespace web.Services.Dexcom.Dtos.Follow;

/// <summary><c>GET /api/Follow/GetFollowers/{familyMemberId}</c>: one follower or invitation on the member's Dexcom account. Names and e-mail addresses are personal data.</summary>
public sealed record GetFollowersFollowResponseDto
{
    /// <summary>The contact's id at Dexcom. Used as <c>contactId</c> to delete the follower.</summary>
    public Guid ContactId { get; init; }

    /// <summary>The follower's name in the member's list, e.g. Mormor.</summary>
    public string ContactName { get; init; } = string.Empty;

    /// <summary>The name the follower sees the member under.</summary>
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Whether the follower gets data. False for an invitation that is not accepted, and for a follower turned off in the Dexcom app.</summary>
    public bool IsEnabled { get; init; }

    /// <summary>Dexcom's state number. Seen so far: 2 = invitation not accepted, 6 = on, 7 = off.</summary>
    public int State { get; init; }

    /// <summary>Dexcom's field IsMonitoringSessionActive.</summary>
    public bool IsMonitoringSessionActive { get; init; }

    /// <summary>Dexcom's permission number. 1 = can see the graph.</summary>
    public int Permissions { get; init; }

    /// <summary>The subscription's or invitation's id at Dexcom.</summary>
    public Guid SubscriptionId { get; init; }

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public DateTimeOffset? ModifiedAtUtc { get; init; }

    /// <summary>When the invitation expires (about 7 days after it was sent). Only meaningful while it is not accepted.</summary>
    public DateTimeOffset? InviteExpiresAtUtc { get; init; }
}
