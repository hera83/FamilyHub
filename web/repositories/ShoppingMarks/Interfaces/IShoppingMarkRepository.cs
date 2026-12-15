using web.Data.Models;
using web.Repositories.ShoppingMarks.Dtos;

namespace web.Repositories.ShoppingMarks.Interfaces;

public interface IShoppingMarkRepository
{
    /// <summary>The week's marks. <paramref name="monday"/> is the Monday of the week.</summary>
    Task<IReadOnlyList<ShoppingMarkDto>> GetForWeekAsync(DateOnly monday, CancellationToken cancellationToken = default);

    /// <summary>The marks on one grocery in one week, or <see cref="ShoppingMarkFlags.None"/>.</summary>
    Task<ShoppingMarkFlags> GetAsync(DateOnly monday, string key, CancellationToken cancellationToken = default);

    /// <summary>Saves the marks on one grocery in one week. <see cref="ShoppingMarkFlags.None"/> removes the row.</summary>
    Task SetAsync(DateOnly monday, string key, ShoppingMarkFlags marks, CancellationToken cancellationToken = default);

    /// <summary>Removes the marks for weeks before <paramref name="monday"/>. Returns the number removed.</summary>
    Task<int> DeleteWeeksBeforeAsync(DateOnly monday, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the marks in one save. Used by the import of the old madplan.db.</summary>
    Task AddRangeAsync(IEnumerable<ShoppingMarkDto> marks, CancellationToken cancellationToken = default);
}
