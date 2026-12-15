using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.RecipeBookSnapshots.Dtos;
using web.Repositories.RecipeBookSnapshots.Interfaces;
using web.Repositories.RecipeBookSnapshots.Mappers;

namespace web.Repositories.RecipeBookSnapshots;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class RecipeBookSnapshotRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IRecipeBookSnapshotRepository
{
    public async Task<RecipeBookSnapshotDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.RecipeBookSnapshots.AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        return entity?.ToDto();
    }

    public async Task SaveAsync(RecipeBookSnapshotDto snapshot, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.RecipeBookSnapshots.OrderBy(x => x.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        if (entity is null)
        {
            dbContext.RecipeBookSnapshots.Add(snapshot.ToEntity());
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
        return await dbContext.RecipeBookSnapshots.AnyAsync(cancellationToken);
    }
}
