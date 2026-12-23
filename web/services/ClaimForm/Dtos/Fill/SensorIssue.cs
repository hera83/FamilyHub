namespace web.Services.ClaimForm.Dtos.Fill;

/// <summary>The answers to »Hvilken fejl oplevede du med G7 sensoren?« on the form. The form's values are in ClaimFormFields.</summary>
public enum SensorIssue
{
    /// <summary>»Sensoren sad fast i applikatoren (G7)«. No more questions.</summary>
    StuckInApplicator,

    /// <summary>»Sensorens klister løsnede sig fra huden før tid (G7)«: Overpatch and the cleaned site.</summary>
    AdhesiveLoosened,

    /// <summary>»Sensoren stoppede med at vise værdier (G7)«: the pump's error message, the cleaned site and how long values were missing.</summary>
    StoppedShowingValues,

    /// <summary>»Sensorfejl 11 (G7)«: when the error came and the cleaned site.</summary>
    SensorError11,

    /// <summary>»Sensoren viste fejlagtige glukoseværdier (G7)«: calibration, examples of the values and the cleaned site.</summary>
    WrongValues,

    /// <summary>»Det var ikke muligt at parre sensoren (G7)«. No more questions.</summary>
    CouldNotPair,

    /// <summary>»Anden fejl«: a description of at most 400 characters.</summary>
    Other,
}
