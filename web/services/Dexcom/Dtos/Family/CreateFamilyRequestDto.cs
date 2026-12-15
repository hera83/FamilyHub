namespace web.Services.Dexcom.Dtos.Family;

// A class, not a record: a record's ToString would print the password.
/// <summary><c>POST /api/Family/Create</c>: a new member with the member's own Dexcom login. The API checks the login at Dexcom before it stores the member.</summary>
public sealed class CreateFamilyRequestDto
{
    /// <summary>The member's name in the family, e.g. Emma. Unique in the family.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The sensor wearer's Dexcom user name, e-mail or phone number with + and country code (e.g. +4512345678).</summary>
    public string AccountName { get; init; } = string.Empty;

    /// <summary>The Dexcom password. Stored encrypted by the API and never shown again. Never log it.</summary>
    public string Password { get; init; } = string.Empty;
}
