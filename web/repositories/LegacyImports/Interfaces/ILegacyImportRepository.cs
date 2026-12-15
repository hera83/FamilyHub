using web.Repositories.LegacyImports.Dtos;

namespace web.Repositories.LegacyImports.Interfaces;

public interface ILegacyImportRepository
{
    /// <summary>All receipts, oldest first.</summary>
    Task<List<LegacyImportDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Writes the receipt for one source. A source has at most one receipt (unique index on <c>Source</c>).</summary>
    Task<LegacyImportDto> CreateAsync(CreateLegacyImportDto dto, CancellationToken cancellationToken = default);
}
