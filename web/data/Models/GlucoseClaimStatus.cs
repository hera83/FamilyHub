namespace web.Data.Models;

/// <summary>Where a claim is. Stored as text.</summary>
public enum GlucoseClaimStatus
{
    /// <summary>Waiting for the background job (also while the member's details for a claim are missing, or until a retry).</summary>
    Queued,

    /// <summary>The background job is filling the form now.</summary>
    Filling,

    /// <summary>»Udfyldt, ikke sendt«: the form was filled and checked, and what it would send is kept. Nothing is sent yet.</summary>
    Filled,

    /// <summary>The form could not be filled. The reason is in <see cref="GlucoseClaim.Problem"/>.</summary>
    Failed,
}
