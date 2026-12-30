namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>The outcome of asking for a claim to be sent.</summary>
public enum SendSensorClaimResult
{
    /// <summary>The background job sends it now, once.</summary>
    Queued,

    /// <summary>The claim cannot be sent as it is: it is not filled with its PDF, or it is already sent or on its way. Nothing is changed.</summary>
    NotReady,

    /// <summary>The claim does not exist any more (removed on another screen).</summary>
    NotFound,
}
