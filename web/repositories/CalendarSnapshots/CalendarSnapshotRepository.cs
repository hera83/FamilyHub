using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.CalendarSnapshots.Dtos;
using web.Repositories.CalendarSnapshots.Interfaces;
using web.Repositories.CalendarSnapshots.Mappers;

namespace web.Repositories.CalendarSnapshots;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class CalendarSnapshotRepository(IDbContextFactory<WebDbContext> dbContextFactory) : ICalendarSnapshotRepository
{
    public async Task<CalendarSnapshotDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.CalendarSnapshots.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        return entity?.ToDto();
    }

    public async Task SaveAsync(CalendarSnapshotDto snapshot, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.CalendarSnapshots.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            dbContext.CalendarSnapshots.Add(snapshot.ToEntity());
        }
        else
        {
            snapshot.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.CalendarSnapshots.AnyAsync(cancellationToken);
    }
}
