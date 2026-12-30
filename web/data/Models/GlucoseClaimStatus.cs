namespace web.Data.Models;

/// <summary>Where a claim is. Stored as text.</summary>
public enum GlucoseClaimStatus
{
    /// <summary>Waiting for the background job (also while the member's details for a claim are missing, or until a retry).</summary>
    Queued,

    /// <summary>The background job is filling the form now.</summary>
    Filling,

    /// <summary>»Udfyldt, ikke sendt«: the form was filled and checked, and what it would send is kept. Nothing is sent. With a problem: »Send« was pressed, but nothing was sent.</summary>
    Filled,

    /// <summary>The form could not be filled. The reason is in <see cref="GlucoseClaim.Problem"/>.</summary>
    Failed,

    /// <summary>The family pressed »Send«: the background job sends it soon (step 86).</summary>
    SendQueued,

    /// <summary>The background job is sending it now. A claim that is still so at a restart is <see cref="SendUnconfirmed"/>.</summary>
    Sending,

    /// <summary>Rubin Medical's form has received it.</summary>
    Sent,

    /// <summary>It left Family Hub, but nobody knows whether it was received. Never sent again unless the family says so.</summary>
    SendUnconfirmed,
}
