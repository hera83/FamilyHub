namespace web.Managers.FamilyLists.Dtos;

/// <summary>
/// A list on the overview. Name and date are shown also when the list is locked; <see cref="Tally"/> is null then, so
/// nothing about the content shows.
/// </summary>
public sealed record FamilyListSummary(
    Guid Id,
    string Name,
    DateOnly? Date,
    bool IsLocked,
    DateTime? ArchivedAt,
    DateTime UpdatedAt,
    ListTally? Tally)
{
    public bool IsArchived => ArchivedAt is not null;
}
