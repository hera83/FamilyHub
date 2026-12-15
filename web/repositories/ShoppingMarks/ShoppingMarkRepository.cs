using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.ShoppingMarks.Dtos;
using web.Repositories.ShoppingMarks.Interfaces;
using web.Repositories.ShoppingMarks.Mappers;

namespace web.Repositories.ShoppingMarks;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class ShoppingMarkRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IShoppingMarkRepository
{
    public async Task<IReadOnlyList<ShoppingMarkDto>> GetForWeekAsync(DateOnly monday, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.ShoppingMarks.AsNoTracking()
            .Where(x => x.Week == monday)
            .Select(ShoppingMarkMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task<ShoppingMarkFlags> GetAsync(DateOnly monday, string key, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.ShoppingMarks.AsNoTracking().FirstOrDefaultAsync(x => x.Week == monday && x.Key == key, cancellationToken);
        return entity?.Marks ?? ShoppingMarkFlags.None;
    }

    public async Task SetAsync(DateOnly monday, string key, ShoppingMarkFlags marks, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.ShoppingMarks.FirstOrDefaultAsync(x => x.Week == monday && x.Key == key, cancellationToken);
        if (marks == ShoppingMarkFlags.None)
        {
            if (entity is null)
            {
                return;
            }

            dbContext.ShoppingMarks.Remove(entity);
        }
        else if (entity is null)
        {
            dbContext.ShoppingMarks.Add(new ShoppingMarkDto(monday, key, marks).ToEntity());
        }
        else
        {
            entity.Marks = marks;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> DeleteWeeksBeforeAsync(DateOnly monday, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.ShoppingMarks.Where(x => x.Week < monday).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.ShoppingMarks.AnyAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<ShoppingMarkDto> marks, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.ShoppingMarks.AddRange(marks.Where(x => x.Marks != ShoppingMarkFlags.None).Select(x => x.ToEntity()));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
