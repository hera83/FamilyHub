using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.GlucosePreferences.Dtos;
using web.Repositories.GlucosePreferences.Interfaces;
using web.Repositories.GlucosePreferences.Mappers;

namespace web.Repositories.GlucosePreferences;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class GlucosePreferenceRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IGlucosePreferenceRepository
{
    public async Task<GlucosePreferenceDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucosePreferences.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(GlucosePreferenceMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(GlucosePreferenceDto preference, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GlucosePreferences.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            dbContext.GlucosePreferences.Add(preference.ToEntity());
        }
        else
        {
            preference.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucosePreferences.AnyAsync(cancellationToken);
    }
}
