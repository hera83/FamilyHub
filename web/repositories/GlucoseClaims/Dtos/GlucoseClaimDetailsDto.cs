using web.Data.Models;

namespace web.Repositories.GlucoseClaims.Dtos;

/// <summary>
/// What the family fills in for a claim: a copy of the sensor (what the box said and when it was put in), when and where it failed,
/// what went wrong and the answers to the form's questions for that. Every field may be empty while it is filled in on the screen;
/// <c>GlucoseClaimManager</c> cleans and checks it (<c>Rules/SensorClaimRules</c>) before it is saved, and the repository only saves
/// it with the required fields (LOT, holdbarhed, the dates, the placement and the fault).
/// </summary>
public sealed record GlucoseClaimDetailsDto
{
    /// <summary>"REF" on the box.</summary>
    public string? Reference { get; init; }

    /// <summary>"LOT" on the box: 7-10 digits.</summary>
    public string? Lot { get; init; }

    /// <summary>"Fremstillet" on the box.</summary>
    public DateOnly? ManufacturedOn { get; init; }

    /// <summary>"Holdbarhed" on the box (the form's »Sensorens udløbsdato«).</summary>
    public DateOnly? ExpiresOn { get; init; }

    /// <summary>The form's »Isætningsdato«.</summary>
    public DateOnly? InsertedOn { get; init; }

    /// <summary>The form's »Datoen hvor sensoren fejlede«.</summary>
    public DateOnly? FailedOn { get; init; }

    /// <summary>The form's »Placering«.</summary>
    public string? Placement { get; init; }

    /// <summary>The form's »Hvilken fejl oplevede du med G7 sensoren?«.</summary>
    public SensorClaimIssue? Issue { get; init; }

    /// <summary>»Brugte du Dexcom Overpatch?«.</summary>
    public bool? UsedOverpatch { get; init; }

    /// <summary>»Rengjorde du indstiksstedet med en spritsserviet?«.</summary>
    public bool? CleanedSite { get; init; }

    /// <summary>»Hvilken fejlmeddelelse fik du i din Tandem insulinpumpe?«.</summary>
    public string? PumpErrorMessage { get; init; }

    /// <summary>»Hvor lang tid manglede sensorværdier, før du fjernede sensoren?«.</summary>
    public string? MissingValuesFor { get; init; }

    /// <summary>»Hvornår fik du sensorfejl 11?«.</summary>
    public SensorClaimMoment? Error11Moment { get; init; }

    /// <summary>»Har du forsøgt at kalibrere sensoren?«.</summary>
    public bool? Calibrated { get; init; }

    /// <summary>»Eksempler på misvisende værdier (CGM + BG)«.</summary>
    public string? WrongValues { get; init; }

    /// <summary>»Beskrivelse«.</summary>
    public string? Description { get; init; }
}
