using web.Repositories.Households.Dtos;

namespace web.Repositories.Households.Interfaces;

public interface IHouseholdRepository
{
    /// <summary>The household with its members in order, or null when nothing has been saved yet.</summary>
    Task<HouseholdDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the whole household in one save: the name, and the members in the given order. Members keep their ids,
    /// new ones are added and members that are not in <paramref name="household"/> are deleted. Returns what was saved.
    /// </summary>
    Task<HouseholdDto> SaveAsync(HouseholdDto household, CancellationToken cancellationToken = default);

    /// <summary>Has the household been saved (a name row or any member)?</summary>
    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
