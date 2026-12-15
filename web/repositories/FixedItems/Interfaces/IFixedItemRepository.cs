using web.Repositories.FixedItems.Dtos;

namespace web.Repositories.FixedItems.Interfaces;

public interface IFixedItemRepository
{
    /// <summary>The fixed items on the week's list: every week's and the week's own. The shopping list sorts them itself.</summary>
    Task<IReadOnlyList<FixedItemDto>> GetForWeekAsync(DateOnly monday, CancellationToken cancellationToken = default);

    Task<FixedItemDto> CreateAsync(CreateFixedItemDto dto, CancellationToken cancellationToken = default);

    /// <summary>Null when it does not exist (removed on another screen).</summary>
    Task<FixedItemDto?> UpdateAsync(Guid id, UpdateFixedItemDto dto, CancellationToken cancellationToken = default);

    /// <summary>Returns what was removed (for "Fortryd"), or null when it did not exist.</summary>
    Task<FixedItemDto?> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Removes the one-week items for weeks before <paramref name="monday"/>. Every week's items stay. Returns the number removed.</summary>
    Task<int> DeleteWeeksBeforeAsync(DateOnly monday, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the items in one save. Used by the import of the old madplan.db.</summary>
    Task AddRangeAsync(IEnumerable<CreateFixedItemDto> items, CancellationToken cancellationToken = default);
}
