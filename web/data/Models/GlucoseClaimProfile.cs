namespace web.Data.Models;

/// <summary>
/// What the claim form asks about a member of the glucose API, written once on Dexcom-indstillinger, so it is ready when a sensor
/// does not last its days: the pump user's name, an optional guardian, contact details, address, the pump's serial number and the
/// clinic. Every field is optional to save (null = not filled in); what a claim still needs is a rule in <c>ClaimProfileRules</c>.
/// Personal data: kept only here, never logged, and deleted when the member is removed.
/// </summary>
public class GlucoseClaimProfile : EntityBase
{
    public const int MaxNameLength = 100;
    public const int MaxEmailLength = 254;
    public const int MaxPhoneLength = 20;
    public const int MaxAddressLength = 200;
    public const int MaxPostalCodeLength = 4;
    public const int MaxCityLength = 100;
    public const int MaxSerialNumberLength = 40;
    public const int MaxClinicLength = 200;

    /// <summary>The member's id in the glucose API (like <see cref="GlucoseDevice.MemberId"/>). No foreign key.</summary>
    public Guid MemberId { get; set; }

    /// <summary>"Pumpebrugerens navn".</summary>
    public string? PumpUserName { get; set; }

    /// <summary>"Eventuelt værge", e.g. a parent of a child.</summary>
    public string? Guardian { get; set; }

    /// <summary>"E-mail".</summary>
    public string? Email { get; set; }

    /// <summary>"Telefon" in the form's format: "00", the country code and the number, e.g. "004512345678".</summary>
    public string? Phone { get; set; }

    /// <summary>"Adresse": the street and number.</summary>
    public string? Address { get; set; }

    /// <summary>"Postnr.": four digits (the form writes "DK-" in front).</summary>
    public string? PostalCode { get; set; }

    /// <summary>"By".</summary>
    public string? City { get; set; }

    /// <summary>"Serienummer Tandem insulinpumpe": digits, at least 6 (the form's number field).</summary>
    public string? PumpSerialNumber { get; set; }

    /// <summary>"Klinik": the clinic that follows the pump user.</summary>
    public string? Clinic { get; set; }
}
