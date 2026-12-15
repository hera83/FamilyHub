namespace web.Data.Models;

/// <summary>A person in the household. The calendar and the school refer to members by <see cref="EntityBase.Id"/> (no foreign key).</summary>
public class FamilyMember : EntityBase
{
    public const int MaxNameLength = 30;

    public string Name { get; set; } = string.Empty;

    public MemberColor Color { get; set; }

    /// <summary>The order the household shows its members in, from 0.</summary>
    public int Position { get; set; }
}
