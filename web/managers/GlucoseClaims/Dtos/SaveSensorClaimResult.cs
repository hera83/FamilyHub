namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>The outcome of saving a claim.</summary>
public enum SaveSensorClaimResult
{
    /// <summary>Saved and in the queue: the background job fills the form when the member's details for a claim are ready.</summary>
    Saved,

    /// <summary>A field is missing or not valid (<c>SensorClaimRules.Errors</c>). Nothing is saved.</summary>
    Invalid,

    /// <summary>The claim does not exist any more (removed on another screen).</summary>
    NotFound,

    /// <summary>The claim is sent, or on its way, so it cannot be changed. Nothing is saved.</summary>
    AlreadySent,

    /// <summary>The sensor was claimed on another screen in the meantime, and a sensor is only claimed once. Nothing is saved.</summary>
    AlreadyClaimed,
}
