namespace web.Data.Models;

/// <summary>
/// What went wrong with the sensor: the answers to »Hvilken fejl oplevede du med G7 sensoren?« on the claim form. Stored as text.
/// The form's texts and the questions each one has are in <c>SensorClaimRules</c>.
/// </summary>
public enum SensorClaimIssue
{
    /// <summary>»Sensoren sad fast i applikatoren«.</summary>
    StuckInApplicator,

    /// <summary>»Sensorens klister løsnede sig fra huden før tid«.</summary>
    AdhesiveLoosened,

    /// <summary>»Sensoren stoppede med at vise værdier«.</summary>
    StoppedShowingValues,

    /// <summary>»Sensorfejl 11«.</summary>
    SensorError11,

    /// <summary>»Sensoren viste fejlagtige glukoseværdier«.</summary>
    WrongValues,

    /// <summary>»Det var ikke muligt at parre sensoren«.</summary>
    CouldNotPair,

    /// <summary>»Anden fejl«.</summary>
    Other,
}
