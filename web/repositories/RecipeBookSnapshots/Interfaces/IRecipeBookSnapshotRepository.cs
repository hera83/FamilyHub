using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Repositories.RecipeBookSnapshots.Interfaces;

public interface IRecipeBookSnapshotRepository
{
    /// <summary>The local copy, or null when none has been saved yet. Throws <c>JsonException</c> if it cannot be read.</summary>
    Task<RecipeBookSnapshotDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the local copy.</summary>
    Task SaveAsync(RecipeBookSnapshotDto snapshot, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
