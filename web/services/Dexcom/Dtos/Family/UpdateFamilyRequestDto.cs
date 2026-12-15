namespace web.Services.Dexcom.Dtos.Family;

/// <summary><c>PUT /api/Family/Update/{id}</c>: what can be changed without a Dexcom login (today the name). A new login is <c>UpdateLogin</c>.</summary>
public sealed record UpdateFamilyRequestDto
{
    /// <summary>The member's new name. Unique in the family (case ignored).</summary>
    public string Name { get; init; } = string.Empty;
}
