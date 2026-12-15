using web.Repositories.FixedItems.Dtos;

namespace web.Managers.ShoppingLists.Dtos;

/// <summary>What the family fills in when adding or changing a <see cref="FixedItemDto"/>.</summary>
public sealed record FixedItemDraft(string Name, decimal Quantity, string Unit, DateOnly? Week);
