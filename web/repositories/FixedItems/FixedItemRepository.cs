using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.FixedItems.Dtos;
using web.Repositories.FixedItems.Interfaces;
using web.Repositories.FixedItems.Mappers;

namespace web.Repositories.FixedItems;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class FixedItemRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IFixedItemRepository
{
    public async Task<IReadOnlyList<FixedItemDto>> GetForWeekAsync(DateOnly monday, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.FixedItems.AsNoTracking()
            .Where(x => x.Week == null || x.Week == monday)
            .Select(FixedItemMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task<FixedItemDto> CreateAsync(CreateFixedItemDto dto, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = dto.ToEntity();
        dbContext.FixedItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<FixedItemDto?> UpdateAsync(Guid id, UpdateFixedItemDto dto, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.FixedItems.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<FixedItemDto?> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.FixedItems.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dbContext.FixedItems.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<int> DeleteWeeksBeforeAsync(DateOnly monday, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.FixedItems.Where(x => x.Week != null && x.Week < monday).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.FixedItems.AnyAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<CreateFixedItemDto> items, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.FixedItems.AddRange(items.Select(x => x.ToEntity()));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
