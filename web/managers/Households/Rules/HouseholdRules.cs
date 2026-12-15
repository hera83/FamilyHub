using web.Data.Models;
using web.Repositories.Households.Dtos;

namespace web.Managers.Households.Rules;

/// <summary>The household's limits and clean-up rules, used before every save and by the import of household.json.</summary>
public static class HouseholdRules
{
    public const int MaxNameLength = Household.MaxNameLength;
    public const int MaxMemberNameLength = FamilyMember.MaxNameLength;
    public const int MaxMembers = 12;

    /// <summary>Cleans up data before it is saved: trims text, drops blanks and duplicates, caps sizes, fixes unknown colours.</summary>
    public static HouseholdDto Normalize(HouseholdDto household)
    {
        var members = (household.Members ?? [])
            .Where(m => m is not null && !string.IsNullOrWhiteSpace(m.Name))
            .DistinctBy(m => m.Id)
            .Take(MaxMembers)
            .Select(m => m with
            {
                Name = Truncate(m.Name.Trim(), MaxMemberNameLength),
                Color = Enum.IsDefined(m.Color) ? m.Color : MemberColor.Sage,
            })
            .ToList();

        return household with
        {
            Name = Truncate((household.Name ?? string.Empty).Trim(), MaxNameLength),
            Members = members,
        };
    }

    /// <summary>The first colour not already used, a sensible default for a new member.</summary>
    public static MemberColor NextFreeColor(HouseholdDto household) =>
        Enum.GetValues<MemberColor>().FirstOrDefault(c => household.Members.All(m => m.Color != c));

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max].TrimEnd();
}
