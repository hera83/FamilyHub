using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Dtos;

/// <summary>A removed section with its items and where it was, for "Fortryd".</summary>
public sealed record RemovedListSection(Guid ListId, int Index, ListSectionDto Section);
