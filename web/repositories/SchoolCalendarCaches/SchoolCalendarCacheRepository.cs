using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.SchoolCalendarCaches.Dtos;
using web.Repositories.SchoolCalendarCaches.Interfaces;
using web.Repositories.SchoolCalendarCaches.Mappers;

namespace web.Repositories.SchoolCalendarCaches;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class SchoolCalendarCacheRepository(IDbContextFactory<WebDbContext> dbContextFactory) : ISchoolCalendarCacheRepository
{
    public async Task<IReadOnlyList<SchoolCalendarCacheDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await dbContext.SchoolCalendarCaches.AsNoTracking().ToListAsync(cancellationToken);
        return [.. entities.Select(x => x.ToDto())];
    }

    public async Task SaveAsync(SchoolCalendarCacheDto cache, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.SchoolCalendarCaches.FirstOrDefaultAsync(x => x.ScheduleId == cache.ScheduleId, cancellationToken);
        if (entity is null)
        {
            dbContext.SchoolCalendarCaches.Add(cache.ToEntity());
        }
        else
        {
            cache.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.SchoolCalendarCaches.AnyAsync(cancellationToken);
    }
}
