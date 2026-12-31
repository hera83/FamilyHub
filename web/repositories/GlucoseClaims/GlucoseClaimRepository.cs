using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.GlucoseClaims.Dtos;
using web.Repositories.GlucoseClaims.Interfaces;
using web.Repositories.GlucoseClaims.Mappers;

namespace web.Repositories.GlucoseClaims;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class GlucoseClaimRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IGlucoseClaimRepository
{
    public async Task<List<GlucoseClaimDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var claims = await dbContext.GlucoseClaims.AsNoTracking().ToListAsync(cancellationToken);
        return [.. claims.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Select(x => x.ToDto())];
    }

    public async Task<GlucoseClaimDto> CreateAsync(
        Guid memberId, Guid? changeId, GlucoseClaimDetailsDto details, bool sendWhenFilled = false, CancellationToken cancellationToken = default)
    {
        var entity = new GlucoseClaim { MemberId = memberId, ChangeId = changeId };
        details.ApplyTo(entity);
        (GlucoseClaimStateDto.Queued with { SendWhenFilled = sendWhenFilled }).ApplyTo(entity);

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        dbContext.GlucoseClaims.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<GlucoseClaimDto?> UpdateAsync(
        Guid id, GlucoseClaimDetailsDto details, GlucoseClaimStateDto state, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GlucoseClaims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        details.ApplyTo(entity);
        state.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<GlucoseClaimDto?> SetStateAsync(Guid id, GlucoseClaimStateDto state, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GlucoseClaims.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        state.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucoseClaims.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task RestoreAsync(GlucoseClaimDto claim, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        if (await dbContext.GlucoseClaims.AnyAsync(x => x.Id == claim.Id, cancellationToken))
        {
            return;
        }

        dbContext.GlucoseClaims.Add(claim.ToEntity());
        await dbContext.SaveChangesAsync(cancellationToken);

        // SaveChanges stamps a new row with now: the claim keeps the time it was made.
        var createdAt = claim.CreatedAt.UtcDateTime;
        await dbContext.GlucoseClaims.Where(x => x.Id == claim.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedAt, createdAt), cancellationToken);
    }

    public async Task<int> DeleteForMemberAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucoseClaims.Where(x => x.MemberId == memberId).ExecuteDeleteAsync(cancellationToken);
    }
}
