using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.GoogleAccounts.Dtos;
using web.Repositories.GoogleAccounts.Interfaces;
using web.Repositories.GoogleAccounts.Mappers;

namespace web.Repositories.GoogleAccounts;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class GoogleAccountRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IGoogleAccountRepository
{
    public async Task<List<GoogleAccountDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GoogleAccounts.AsNoTracking()
            .OrderBy(x => x.ConnectedAt)
            .ThenBy(x => x.CreatedAt)
            .Select(GoogleAccountMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public async Task<GoogleAccountDto> SaveAsync(GoogleAccountDto account, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await UpsertAsync(dbContext, account, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task SaveAllAsync(IEnumerable<GoogleAccountDto> accounts, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        foreach (var account in accounts)
        {
            await UpsertAsync(dbContext, account, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GoogleAccounts.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    // Finds the account by GoogleUserId among the tracked and the saved rows, so one save can hold several accounts.
    private static async Task<GoogleAccount> UpsertAsync(WebDbContext dbContext, GoogleAccountDto account, CancellationToken cancellationToken)
    {
        var entity = dbContext.GoogleAccounts.Local.FirstOrDefault(x => x.GoogleUserId == account.GoogleUserId)
            ?? await dbContext.GoogleAccounts.FirstOrDefaultAsync(x => x.GoogleUserId == account.GoogleUserId, cancellationToken);
        if (entity is null)
        {
            entity = account.ToEntity();
            dbContext.GoogleAccounts.Add(entity);
        }
        else
        {
            account.ApplyTo(entity);
        }

        return entity;
    }

    public async Task<bool> AnyAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GoogleAccounts.AnyAsync(cancellationToken);
    }
}
