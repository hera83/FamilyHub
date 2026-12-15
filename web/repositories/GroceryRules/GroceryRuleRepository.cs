using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.GroceryRules.Dtos;
using web.Repositories.GroceryRules.Interfaces;
using web.Repositories.GroceryRules.Mappers;

namespace web.Repositories.GroceryRules;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class GroceryRuleRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IGroceryRuleRepository
{
    public async Task<IReadOnlyList<GroceryRuleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await dbContext.GroceryRules.AsNoTracking().OrderBy(x => x.Key).ToListAsync(cancellationToken);
        return [.. entities.Select(x => x.ToDto())];
    }

    public async Task SaveAsync(GroceryRuleDto rule, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rule);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GroceryRules.FirstOrDefaultAsync(x => x.Key == rule.Key, cancellationToken);
        if (entity is null)
        {
            dbContext.GroceryRules.Add(rule.ToEntity());
        }
        else
        {
            rule.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GroceryRules.Where(x => x.Key == key).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GroceryRules.AnyAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<GroceryRuleDto> rules, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.GroceryRules.AddRange(rules.Select(x => x.ToEntity()));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
