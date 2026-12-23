namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>How a question about the fault is answered.</summary>
public enum SensorClaimAnswerKind
{
    /// <summary>»Ja« or »Nej«.</summary>
    YesNo,

    /// <summary>»Under sensorens opvarmningsperiode« or »Midt i igangværende sensorsession«.</summary>
    Moment,

    /// <summary>A short text (at most 200 characters).</summary>
    Text,

    /// <summary>A longer text (»Beskrivelse«, at most 400 characters).</summary>
    LongText,
}
