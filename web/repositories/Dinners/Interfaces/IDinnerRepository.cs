using web.Data.Models;
using web.Repositories.Dinners.Dtos;

namespace web.Repositories.Dinners.Interfaces;

public interface IDinnerRepository
{
    /// <summary>The dishes in [<paramref name="from"/>, <paramref name="toExclusive"/>), by date.</summary>
    Task<IReadOnlyList<DinnerDto>> GetRangeAsync(DateOnly from, DateOnly toExclusive, CancellationToken cancellationToken = default);

    /// <summary>Saves the dish as its date's course. Replaces the course if it was planned.</summary>
    Task SaveAsync(DinnerDto dish, CancellationToken cancellationToken = default);

    /// <summary>Removes one course. Returns what was removed, or null if it was not planned.</summary>
    Task<DinnerDto?> DeleteAsync(DateOnly date, DinnerCourse course, CancellationToken cancellationToken = default);

    /// <summary>
    /// Makes <paramref name="dishes"/> the whole dinner on each of <paramref name="dates"/> in one save: courses not in the list are
    /// removed. Every dish must be on one of the dates.
    /// </summary>
    Task ReplaceDaysAsync(IReadOnlyCollection<DateOnly> dates, IReadOnlyCollection<DinnerDto> dishes, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the dishes in one save. Used by the import of the old madplan.db.</summary>
    Task AddRangeAsync(IEnumerable<DinnerDto> dishes, CancellationToken cancellationToken = default);
}
