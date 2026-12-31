namespace web.Data.Models;

/// <summary>
/// A claim over a member's sensor that did not last its days, as the family filled it in ("Reklamér" at "Skiftet"): a copy of the
/// sensor (what the box said and when it was put in), when and where it failed, what went wrong and the answers to the claim form's
/// questions for that. The background job fills the claim form with it and the member's details for a claim and keeps what the form
/// would send, sends it when the family has said so ("Reklamér" or "Send") and keeps the form's answer. The rows are also the family's
/// list of claims. Personal data: never logged, and deleted when the member is removed.
/// </summary>
public class GlucoseClaim : EntityBase
{
    public const int MaxReferenceLength = GlucoseDeviceChange.MaxReferenceLength;
    public const int MaxLotLength = 10;
    public const int MaxTextLength = 200;
    public const int MaxDescriptionLength = 400;
    public const int MaxProblemMessageLength = 500;
    public const int MaxReceiptReferenceLength = 100;
    public const int MaxReceiptTextLength = 4000;

    /// <summary>The member's id in the glucose API (like <see cref="GlucoseDevice.MemberId"/>). No foreign key.</summary>
    public Guid MemberId { get; set; }

    /// <summary>The change (<see cref="GlucoseDeviceChange"/>) the sensor was put in with, or null when it is not known. No foreign key.</summary>
    public Guid? ChangeId { get; set; }

    /// <summary>"REF" on the box, copied from the change. Null when not known.</summary>
    public string? Reference { get; set; }

    /// <summary>"LOT" on the box: 7-10 digits as the form wants them.</summary>
    public string Lot { get; set; } = string.Empty;

    /// <summary>"Fremstillet" on the box. Null when not known.</summary>
    public DateOnly? ManufacturedOn { get; set; }

    /// <summary>"Holdbarhed" on the box: the form's »Sensorens udløbsdato«.</summary>
    public DateOnly ExpiresOn { get; set; }

    /// <summary>The form's »Isætningsdato«: the day the sensor was put in (in the household's time zone).</summary>
    public DateOnly InsertedOn { get; set; }

    /// <summary>The form's »Datoen hvor sensoren fejlede«.</summary>
    public DateOnly FailedOn { get; set; }

    /// <summary>The form's »Placering«, e.g. "Arm venstre side".</summary>
    public string Placement { get; set; } = string.Empty;

    public SensorClaimIssue Issue { get; set; }

    /// <summary>»Brugte du Dexcom Overpatch?« (the adhesive loosened).</summary>
    public bool? UsedOverpatch { get; set; }

    /// <summary>»Rengjorde du indstiksstedet med en spritsserviet?«.</summary>
    public bool? CleanedSite { get; set; }

    /// <summary>»Hvilken fejlmeddelelse fik du i din Tandem insulinpumpe?« (stopped showing values).</summary>
    public string? PumpErrorMessage { get; set; }

    /// <summary>»Hvor lang tid manglede sensorværdier, før du fjernede sensoren?« (stopped showing values).</summary>
    public string? MissingValuesFor { get; set; }

    /// <summary>»Hvornår fik du sensorfejl 11?«.</summary>
    public SensorClaimMoment? Error11Moment { get; set; }

    /// <summary>»Har du forsøgt at kalibrere sensoren?« (wrong values).</summary>
    public bool? Calibrated { get; set; }

    /// <summary>»Eksempler på misvisende værdier (CGM + BG)« (wrong values).</summary>
    public string? WrongValues { get; set; }

    /// <summary>»Beskrivelse« (another fault), at most 400 characters.</summary>
    public string? Description { get; set; }

    public GlucoseClaimStatus Status { get; set; }

    /// <summary>"Reklamér" was the yes to send it: it goes on to be sent by itself when the form is filled. False when the family must press "Send".</summary>
    public bool SendWhenFilled { get; set; }

    /// <summary>Why the last try failed, or null.</summary>
    public GlucoseClaimProblem? Problem { get; set; }

    /// <summary>The failure in Danish (names fields, never values), or null.</summary>
    public string? ProblemMessage { get; set; }

    /// <summary>How many tries failed in a row because the form could not be reached, was too slow or the browser was missing.</summary>
    public int Attempts { get; set; }

    /// <summary>When to try again (UTC), or null for as soon as possible.</summary>
    public DateTime? NextAttemptAt { get; set; }

    /// <summary>When the form was filled (UTC), or null.</summary>
    public DateTime? FilledAt { get; set; }

    /// <summary>What the form would send: a JSON array of { "label", "value" }, or null.</summary>
    public string? FilledFieldsJson { get; set; }

    /// <summary>When it was sent (UTC), or tried when nobody knows whether it was received. Null until then.</summary>
    public DateTime? SentAt { get; set; }

    /// <summary>The id or case number in the form's answer, or null when it had none.</summary>
    public string? ReceiptReference { get; set; }

    /// <summary>The form's own id for the sending, sent with the claim. Null until it is sent.</summary>
    public string? ReceiptRequestId { get; set; }

    /// <summary>The text the form showed after »Send«, or null.</summary>
    public string? ReceiptText { get; set; }

    /// <summary>The form's answer as it came (shortened), or null.</summary>
    public string? ReceiptResponse { get; set; }
}
