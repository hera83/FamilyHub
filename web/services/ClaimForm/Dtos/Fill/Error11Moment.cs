namespace web.Services.ClaimForm.Dtos.Fill;

/// <summary>The answers to »Hvornår fik du sensorfejl 11?« on the form.</summary>
public enum Error11Moment
{
    /// <summary>»Under sensorens opvarmningsperiode«.</summary>
    WarmUp,

    /// <summary>»Midt i igangværende sensorsession«.</summary>
    MidSession,
}
