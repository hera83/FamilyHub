namespace web.Services.Dexcom.Dtos.Family;

// A class, not a record: a record's ToString would print the password.
/// <summary><c>PUT /api/Family/UpdateLogin/{id}</c>: a new Dexcom login. The API checks it at Dexcom, and a passive member becomes active again. The name is not changed.</summary>
public sealed class UpdateLoginFamilyRequestDto
{
    /// <summary>A new Dexcom user name, e-mail or phone number, or null for unchanged. It must belong to the same Dexcom account.</summary>
    public string? AccountName { get; init; }

    /// <summary>The Dexcom password (new or the same). Stored encrypted by the API and never shown again. Never log it.</summary>
    public string Password { get; init; } = string.Empty;
}
