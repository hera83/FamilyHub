using web.Data.Models;

namespace web.Managers.FamilyLists.Dtos;

/// <summary>
/// An item as typed. The manager cleans it and keeps only what the section's kind uses: the count only for guests,
/// a status the kind has (otherwise the kind's first). <see cref="Person"/> is ignored when <see cref="MemberId"/> is set.
/// When updating, <see cref="SectionId"/> moves the item to another section of the list (null = stays), and a null
/// <see cref="Status"/> keeps the status it has.
/// </summary>
public sealed record ListItemDraft(
    string Text,
    string? Note = null,
    string? Person = null,
    Guid? MemberId = null,
    decimal? Amount = null,
    int Count = 1,
    ListItemStatus? Status = null,
    Guid? SectionId = null);
