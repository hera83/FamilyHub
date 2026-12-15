namespace web.Repositories.Households.Dtos;

/// <summary>The household: its name and members in the order they are shown. Always read and saved as a whole.</summary>
public sealed record HouseholdDto
{
    public static HouseholdDto Empty { get; } = new();

    /// <summary>E.g. "Familien Hansen", shown in the greeting on the home screen.</summary>
    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<FamilyMemberDto> Members { get; init; } = [];

    public FamilyMemberDto? FindMember(Guid id) => Members.FirstOrDefault(m => m.Id == id);
}
