using web.Repositories.GoogleAccounts.Dtos;

namespace web.Repositories.GoogleAccounts.Interfaces;

public interface IGoogleAccountRepository
{
    /// <summary>All connected accounts, the first connected first.</summary>
    Task<List<GoogleAccountDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds the account, or updates the one with the same <see cref="GoogleAccountDto.GoogleUserId"/> (connected again). A new row keeps
    /// <see cref="GoogleAccountDto.Id"/> when it is set, so "Fortryd" after a removal brings the same account back. Returns what was saved.
    /// </summary>
    Task<GoogleAccountDto> SaveAsync(GoogleAccountDto account, CancellationToken cancellationToken = default);

    /// <summary>Like <see cref="SaveAsync(GoogleAccountDto, CancellationToken)"/> for several accounts in one save, so either all or none are saved.</summary>
    Task SaveAllAsync(IEnumerable<GoogleAccountDto> accounts, CancellationToken cancellationToken = default);

    /// <summary>True if the account existed.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
