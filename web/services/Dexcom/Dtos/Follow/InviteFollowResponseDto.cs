namespace web.Services.Dexcom.Dtos.Follow;

/// <summary>
/// <c>POST /api/Follow/Invite/{familyMemberId}</c>: the invitation that was sent. The follower is in the list with
/// <c>IsEnabled</c> false until the invitation is accepted.
/// </summary>
public sealed record InviteFollowResponseDto
{
    /// <summary>The new contact's id at Dexcom. Used as <c>contactId</c> to delete the follower again.</summary>
    public Guid ContactId { get; init; }

    /// <summary>The invitation's id (SubscriptionId in the list of followers).</summary>
    public Guid SubscriptionId { get; init; }

    public string ContactName { get; init; } = string.Empty;

    public string EmailAddress { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    /// <summary>The alerts the invitation was sent with, in mmol/L.</summary>
    public FollowAlertsDto? Alerts { get; init; }
}
