using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.Dinners.Dtos;
using web.Repositories.Dinners.Interfaces;
using web.Repositories.Dinners.Mappers;

namespace web.Repositories.Dinners;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class DinnerRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IDinnerRepository
{
    public async Task<IReadOnlyList<DinnerDto>> GetRangeAsync(DateOnly from, DateOnly toExclusive, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Dinners.AsNoTracking()
            .Where(x => x.Date >= from && x.Date < toExclusive)
            .OrderBy(x => x.Date)
            .Select(DinnerMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveAsync(DinnerDto dish, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dish);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.Dinners.FirstOrDefaultAsync(x => x.Date == dish.Date && x.Course == dish.Course, cancellationToken);
        if (entity is null)
        {
            dbContext.Dinners.Add(dish.ToEntity());
        }
        else
        {
            dish.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<DinnerDto?> DeleteAsync(DateOnly date, DinnerCourse course, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.Dinners.FirstOrDefaultAsync(x => x.Date == date && x.Course == course, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dbContext.Dinners.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task ReplaceDaysAsync(IReadOnlyCollection<DateOnly> dates, IReadOnlyCollection<DinnerDto> dishes, CancellationToken cancellationToken = default)
    {
        if (dishes.Any(d => !dates.Contains(d.Date)))
        {
            throw new ArgumentException("Every dish must be on one of the dates.", nameof(dishes));
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await dbContext.Dinners.Where(x => dates.Contains(x.Date)).ToListAsync(cancellationToken);

        // Date and course are unique: a row keeps them and gets the new dish, so the save never breaks the index halfway.
        foreach (var date in dates.Distinct())
        {
            foreach (var course in Enum.GetValues<DinnerCourse>())
            {
                var entity = entities.FirstOrDefault(x => x.Date == date && x.Course == course);
                var wanted = dishes.FirstOrDefault(d => d.Date == date && d.Course == course);
                if (wanted is null)
                {
                    if (entity is not null)
                    {
                        dbContext.Dinners.Remove(entity);
                    }
                }
                else if (entity is null)
                {
                    dbContext.Dinners.Add(wanted.ToEntity());
                }
                else
                {
                    wanted.ApplyTo(entity);
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> SetServingsAsync(DateOnly date, int? servings, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await dbContext.Dinners.Where(x => x.Date == date).ToListAsync(cancellationToken);
        foreach (var entity in entities)
        {
            entity.Servings = servings;
        }

        // Tracked rather than ExecuteUpdate, so UpdatedAt is set like every other change.
        await dbContext.SaveChangesAsync(cancellationToken);
        return entities.Count;
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Dinners.AnyAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<DinnerDto> dishes, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.Dinners.AddRange(dishes.Select(d => d.ToEntity()));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
