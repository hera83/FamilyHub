using web.Data.Models;

namespace web.Repositories.Households.Dtos;

/// <summary>A person in the household. The calendar and the school refer to members by <see cref="Id"/>.</summary>
public sealed record FamilyMemberDto
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public string Name { get; init; } = string.Empty;

    public MemberColor Color { get; init; } = MemberColor.Sage;

    /// <summary>"C" for Charlotte, "AM" for Anne Marie.</summary>
    public string Initials
    {
        get
        {
            var words = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return words.Length switch
            {
                0 => "?",
                1 => words[0][..1].ToUpperInvariant(),
                _ => string.Concat(words[0][..1], words[1][..1]).ToUpperInvariant(),
            };
        }
    }
}
