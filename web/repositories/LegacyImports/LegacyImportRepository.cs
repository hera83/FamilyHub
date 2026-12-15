using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.LegacyImports.Dtos;
using web.Repositories.LegacyImports.Interfaces;
using web.Repositories.LegacyImports.Mappers;

namespace web.Repositories.LegacyImports;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class LegacyImportRepository(IDbContextFactory<WebDbContext> dbContextFactory) : ILegacyImportRepository
{
    public async Task<List<LegacyImportDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.LegacyImports.AsNoTracking()
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(LegacyImportMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task<LegacyImportDto> CreateAsync(CreateLegacyImportDto dto, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = dto.ToEntity();
        dbContext.LegacyImports.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }
}
