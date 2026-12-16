namespace web.Managers.Glucose.Dtos;

// A class, not a record: a record's ToString would print the password.
/// <summary>A new family member for the glucose API, as typed on the settings page: the name and the member's own Dexcom login.</summary>
public sealed class GlucoseMemberDraft
{
    /// <summary>The name in the family, e.g. Emma. The same name as in the household gives the same colour.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The Dexcom user name, e-mail or phone number with + and country code.</summary>
    public string AccountName { get; init; } = string.Empty;

    /// <summary>The Dexcom password. Passed straight on to the glucose API and never kept, shown or logged.</summary>
    public string Password { get; init; } = string.Empty;
}
