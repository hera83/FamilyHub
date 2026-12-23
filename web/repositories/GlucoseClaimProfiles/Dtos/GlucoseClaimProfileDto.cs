namespace web.Repositories.GlucoseClaimProfiles.Dtos;

/// <summary>
/// A member's details for a sensor claim, as the claim form asks for them. Every field may be empty (null = not filled in).
/// <c>GlucoseClaimManager</c> cleans and checks it (<c>Rules/ClaimProfileRules</c>) before it is saved.
/// </summary>
public sealed record GlucoseClaimProfileDto
{
    /// <summary>The member's id in the glucose API.</summary>
    public Guid MemberId { get; init; }

    /// <summary>"Pumpebrugerens navn".</summary>
    public string? PumpUserName { get; init; }

    /// <summary>"Eventuelt værge".</summary>
    public string? Guardian { get; init; }

    /// <summary>"E-mail".</summary>
    public string? Email { get; init; }

    /// <summary>"Telefon", saved as "00" + country code + number (e.g. "004512345678").</summary>
    public string? Phone { get; init; }

    /// <summary>"Adresse".</summary>
    public string? Address { get; init; }

    /// <summary>"Postnr.", saved as four digits.</summary>
    public string? PostalCode { get; init; }

    /// <summary>"By".</summary>
    public string? City { get; init; }

    /// <summary>"Serienummer Tandem insulinpumpe".</summary>
    public string? PumpSerialNumber { get; init; }

    /// <summary>"Klinik".</summary>
    public string? Clinic { get; init; }

    /// <summary>Nothing is filled in.</summary>
    public bool IsEmpty =>
        string.IsNullOrWhiteSpace(PumpUserName) && string.IsNullOrWhiteSpace(Guardian) && string.IsNullOrWhiteSpace(Email) &&
        string.IsNullOrWhiteSpace(Phone) && string.IsNullOrWhiteSpace(Address) && string.IsNullOrWhiteSpace(PostalCode) &&
        string.IsNullOrWhiteSpace(City) && string.IsNullOrWhiteSpace(PumpSerialNumber) && string.IsNullOrWhiteSpace(Clinic);
}
