using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Dtos;

/// <summary>A removed item and where it was, for "Fortryd".</summary>
public sealed record RemovedListItem(Guid ListId, Guid SectionId, int Index, ListItemDto Item);
