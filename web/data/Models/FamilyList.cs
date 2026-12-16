namespace web.Data.Models;

/// <summary>
/// One of the family's lists ("Julegaver", "Julefrokost 2026"). It has one or more <see cref="ListSection"/>s with the items.
/// Called FamilyList so it is never confused with <c>List&lt;T&gt;</c>.
/// </summary>
public class FamilyList : EntityBase
{
    public const int MaxNameLength = 60;

    /// <summary>Room for a hash from PasswordHasher (about 84 characters today).</summary>
    public const int MaxPinHashLength = 200;

    public string Name { get; set; } = string.Empty;

    /// <summary>The day the list is for (a party, Christmas Eve). Null = no date.</summary>
    public DateOnly? Date { get; set; }

    /// <summary>The PIN code's hash (PasswordHasher). Null = not locked. The code itself is never stored.</summary>
    public string? PinHash { get; set; }

    /// <summary>When the list was archived (UTC). Null = active.</summary>
    public DateTime? ArchivedAt { get; set; }

    public List<ListSection> Sections { get; set; } = [];
}
