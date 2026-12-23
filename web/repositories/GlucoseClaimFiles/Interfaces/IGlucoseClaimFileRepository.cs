using web.Data.Models;
using web.Repositories.GlucoseClaimFiles.Dtos;

namespace web.Repositories.GlucoseClaimFiles.Interfaces;

public interface IGlucoseClaimFileRepository
{
    /// <summary>Every claim's files, oldest first.</summary>
    Task<List<GlucoseClaimFileDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>One file, or null.</summary>
    Task<GlucoseClaimFileDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The file and its full path on disk, or null when the row or the file is missing.</summary>
    Task<GlucoseClaimFileContentDto?> GetContentAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves a claim's file: writes it to <c>app_files/GlucoseClaimFiles/&lt;guid&gt;.&lt;ext&gt;</c> first and the row afterwards, and
    /// replaces the claim's earlier file of the same kind. Deletes the new file again when the row cannot be saved. Throws
    /// <see cref="ArgumentException"/> for a type that is not allowed, a missing name or a file that is empty or too big.
    /// </summary>
    Task<GlucoseClaimFileDto> SaveAsync(CreateGlucoseClaimFileDto dto, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Deletes the claims' files (only one kind when <paramref name="kind"/> is set), rows and files. Returns how many rows there were.</summary>
    Task<int> DeleteForClaimsAsync(IReadOnlyCollection<Guid> claimIds, GlucoseClaimFileKind? kind = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cleans up at start-up: rows for claims that are not in <paramref name="claimIds"/> (with their files), rows whose file is gone,
    /// and files in <c>app_files/GlucoseClaimFiles/</c> with the repository's own names that no row knows. Other files are never touched.
    /// </summary>
    Task<StrayGlucoseClaimFilesDto> RemoveStrayAsync(IReadOnlyCollection<Guid> claimIds, CancellationToken cancellationToken = default);
}
