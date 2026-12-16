using web.Repositories.FamilyLists.Dtos;

namespace web.Managers.FamilyLists.Dtos;

/// <summary>"Fra ønskeliste": a list without a PIN code and the wishes in its wish sections, in order.</summary>
public sealed record WishList(Guid ListId, string Name, IReadOnlyList<ListItemDto> Wishes);
