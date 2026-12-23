using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Repositories.GlucoseClaimProfiles.Dtos;
using web.Repositories.GlucoseClaimProfiles.Interfaces;
using web.Repositories.GlucoseClaimProfiles.Mappers;

namespace web.Repositories.GlucoseClaimProfiles;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class GlucoseClaimProfileRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IGlucoseClaimProfileRepository
{
    public async Task<List<GlucoseClaimProfileDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var profiles = await dbContext.GlucoseClaimProfiles.AsNoTracking()
            .Select(GlucoseClaimProfileMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return [.. profiles.OrderBy(x => x.MemberId)];
    }

    public async Task SaveAsync(GlucoseClaimProfileDto profile, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GlucoseClaimProfiles.FirstOrDefaultAsync(x => x.MemberId == profile.MemberId, cancellationToken);
        if (entity is null)
        {
            dbContext.GlucoseClaimProfiles.Add(profile.ToEntity());
        }
        else
        {
            profile.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucoseClaimProfiles.Where(x => x.MemberId == memberId).ExecuteDeleteAsync(cancellationToken) > 0;
    }
}
