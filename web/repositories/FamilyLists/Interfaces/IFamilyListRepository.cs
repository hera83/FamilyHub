using web.Repositories.FamilyLists.Dtos;

namespace web.Repositories.FamilyLists.Interfaces;

public interface IFamilyListRepository
{
    /// <summary>Every list (also archived) with sections and items in order, oldest list first.</summary>
    Task<IReadOnlyList<FamilyListDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>One list with sections and items in order, or null.</summary>
    Task<FamilyListDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The list's PIN code hash. Null when the list does not exist.</summary>
    Task<FamilyListLockDto?> GetLockAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new list with its sections and items (with their ids, so "Fortryd" can put a deleted list back as it was) and the
    /// PIN code hash in one save. Throws if the id is taken.
    /// </summary>
    Task<FamilyListDto> CreateAsync(FamilyListDto list, string? pinHash = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the whole list in one save: name, date, archive, and the sections and items in the given order. Sections and items
    /// keep their ids (an item may move to another section), new ones are added, and the ones left out are deleted. The PIN code
    /// is not touched. Returns what was saved, or null when the list does not exist.
    /// </summary>
    Task<FamilyListDto?> SaveAsync(FamilyListDto list, CancellationToken cancellationToken = default);

    /// <summary>Sets or removes (null) the PIN code hash. False when the list does not exist.</summary>
    Task<bool> SetPinHashAsync(Guid id, string? pinHash, CancellationToken cancellationToken = default);

    /// <summary>Deletes the list with its sections and items. False when it did not exist.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
