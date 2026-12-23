namespace web.Services.ClaimForm.Dtos.Fill;

/// <summary>
/// Everything the claim form needs for a Dexcom G7 sensor. The form's two confirmations, »Reklamation« and the product are set by
/// the service. Texts are written as they are; the phone number is in the form's format (0045XXXXXXXX) and the postal code is
/// 4 digits (the service writes »DK-« in front).
/// </summary>
public sealed class FillRequestDto
{
    public string PumpUserName { get; set; } = string.Empty;
    public string? Guardian { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PumpSerialNumber { get; set; } = string.Empty;
    public string Clinic { get; set; } = string.Empty;

    /// <summary>The sensor's LOT number from the box (7-10 characters on the form).</summary>
    public string Lot { get; set; } = string.Empty;

    public DateOnly ExpiresOn { get; set; }
    public DateOnly InsertedOn { get; set; }
    public DateOnly FailedOn { get; set; }
    public string Placement { get; set; } = string.Empty;
    public SensorIssue Issue { get; set; }

    // The issue's own questions. Only the ones the issue has are used (ClaimFormFields.Answers).
    public bool? UsedOverpatch { get; set; }
    public bool? CleanedSite { get; set; }
    public string? PumpErrorMessage { get; set; }
    public string? MissingValuesFor { get; set; }
    public Error11Moment? Error11Moment { get; set; }
    public bool? Calibrated { get; set; }
    public string? WrongValues { get; set; }
    public string? Description { get; set; }
}
