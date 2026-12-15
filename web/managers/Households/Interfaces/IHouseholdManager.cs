using web.Repositories.Households.Dtos;

namespace web.Managers.Households.Interfaces;

/// <summary>
/// The household, shared by every screen. Changes made on one screen are pushed to all others through <see cref="Changed"/>.
/// </summary>
public interface IHouseholdManager
{
    /// <summary>The household as it is now. Empty until <see cref="LoadAsync"/> has run at start-up.</summary>
    HouseholdDto Current { get; }

    /// <summary>Raised after a successful save. May be raised from any thread.</summary>
    event Action<HouseholdDto>? Changed;

    /// <summary>Reads the household from app.db. Called once at start-up, after the import of the old data.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Applies <paramref name="update"/>, cleans up, saves and notifies all screens. Updates run one at a time.</summary>
    Task<HouseholdDto> UpdateAsync(Func<HouseholdDto, HouseholdDto> update, CancellationToken cancellationToken = default);
}
