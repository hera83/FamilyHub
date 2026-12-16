using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Dtos;

/// <summary>A new copy of a list, and the access to it on this screen when it has a PIN code (it keeps the original's).</summary>
public sealed record CopiedFamilyList(FamilyListDto List, ListAccess? Access);
