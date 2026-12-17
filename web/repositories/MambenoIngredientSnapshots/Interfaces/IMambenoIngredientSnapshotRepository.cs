using web.Repositories.MambenoIngredientSnapshots.Dtos;

namespace web.Repositories.MambenoIngredientSnapshots.Interfaces;

public interface IMambenoIngredientSnapshotRepository
{
    /// <summary>The local copy, or null when none has been saved yet. Throws <c>JsonException</c> if it cannot be read.</summary>
    Task<MambenoIngredientSnapshotDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the local copy. The row is created the first time.</summary>
    Task SaveAsync(MambenoIngredientSnapshotDto snapshot, CancellationToken cancellationToken = default);
}
