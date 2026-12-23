namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>
/// What the family fills in for a claim, in the order "Reklamér" asks for it: where the sensor sat, what went wrong and the fault's
/// questions, and the sensor. The names, the questions each fault has and the rules are in <c>Rules/SensorClaimRules</c>.
/// </summary>
public enum SensorClaimField
{
    Placement,
    Issue,
    UsedOverpatch,
    PumpErrorMessage,
    Error11Moment,
    Calibrated,
    WrongValues,
    CleanedSite,
    MissingValuesFor,
    Description,
    Lot,
    ExpiresOn,
    InsertedOn,
    FailedOn,
}
