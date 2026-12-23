namespace web.Data.Models;

/// <summary>The answers to »Hvornår fik du sensorfejl 11?« on the claim form. Stored as text.</summary>
public enum SensorClaimMoment
{
    /// <summary>»Under sensorens opvarmningsperiode«.</summary>
    WarmUp,

    /// <summary>»Midt i igangværende sensorsession«.</summary>
    MidSession,
}
