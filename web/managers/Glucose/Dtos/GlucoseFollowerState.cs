namespace web.Managers.Glucose.Dtos;

/// <summary>Whether a follower on the member's Dexcom account gets the member's glucose.</summary>
public enum GlucoseFollowerState
{
    /// <summary>Dexcom sends the member's glucose to the follower. Only these are counted.</summary>
    Following,

    /// <summary>Invited, and the invitation is not accepted yet.</summary>
    Invited,

    /// <summary>Invited, but the invitation expired before it was accepted: the member has to invite again in the Dexcom app.</summary>
    InviteExpired,

    /// <summary>A follower turned off in the Dexcom app: gets nothing until it is turned on again.</summary>
    Off,
}
