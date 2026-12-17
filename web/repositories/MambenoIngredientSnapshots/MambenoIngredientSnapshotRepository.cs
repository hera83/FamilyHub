using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.MambenoIngredientSnapshots.Dtos;
using web.Repositories.MambenoIngredientSnapshots.Interfaces;
using web.Repositories.MambenoIngredientSnapshots.Mappers;

namespace web.Repositories.MambenoIngredientSnapshots;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class MambenoIngredientSnapshotRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IMambenoIngredientSnapshotRepository
{
    public async Task<MambenoIngredientSnapshotDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.MambenoIngredientSnapshots.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        return entity?.ToDto();
    }

    public async Task SaveAsync(MambenoIngredientSnapshotDto snapshot, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.MambenoIngredientSnapshots.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            dbContext.MambenoIngredientSnapshots.Add(snapshot.ToEntity());
        }
        else
        {
            snapshot.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
