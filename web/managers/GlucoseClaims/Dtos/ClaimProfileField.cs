namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>The fields of the claim form, in the form's order. The names and rules are in <c>Rules/ClaimProfileRules</c>.</summary>
public enum ClaimProfileField
{
    PumpUserName,
    Guardian,
    Email,
    Phone,
    Address,
    PostalCode,
    City,
    PumpSerialNumber,
    Clinic,
}
