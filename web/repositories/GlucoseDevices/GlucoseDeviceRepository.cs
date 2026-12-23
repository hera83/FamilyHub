using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Repositories.GlucoseDevices.Dtos;
using web.Repositories.GlucoseDevices.Interfaces;
using web.Repositories.GlucoseDevices.Mappers;

namespace web.Repositories.GlucoseDevices;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory.
public class GlucoseDeviceRepository(IDbContextFactory<WebDbContext> dbContextFactory) : IGlucoseDeviceRepository
{
    public async Task<List<GlucoseDeviceDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var devices = await dbContext.GlucoseDevices.AsNoTracking()
            .Select(GlucoseDeviceMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return [.. devices.OrderBy(x => x.MemberId).ThenBy(x => x.Kind)];
    }

    public async Task SaveAsync(GlucoseDeviceDto device, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GlucoseDevices
            .FirstOrDefaultAsync(x => x.MemberId == device.MemberId && x.Kind == device.Kind, cancellationToken);
        if (entity is null)
        {
            dbContext.GlucoseDevices.Add(device.ToEntity());
        }
        else
        {
            device.ApplyTo(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RegisterChangeAsync(
        GlucoseDeviceDto device, DeviceProductDto? product, bool correctsLatest, CancellationToken cancellationToken = default)
    {
        if (device.ChangedAt is not { } changedAt)
        {
            throw new ArgumentException("A change needs the time it was changed.", nameof(device));
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GlucoseDevices
            .FirstOrDefaultAsync(x => x.MemberId == device.MemberId && x.Kind == device.Kind, cancellationToken);
        if (entity is null)
        {
            dbContext.GlucoseDevices.Add(device.ToEntity());
        }
        else
        {
            device.ApplyTo(entity);
        }

        var change = correctsLatest
            ? await dbContext.GlucoseDeviceChanges
                .Where(x => x.MemberId == device.MemberId && x.Kind == device.Kind)
                .OrderByDescending(x => x.ChangedAt).ThenByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken)
            : null;
        if (change is null)
        {
            change = new GlucoseDeviceChange { MemberId = device.MemberId, Kind = device.Kind };
            dbContext.GlucoseDeviceChanges.Add(change);
        }

        change.ChangedAt = changedAt.UtcDateTime;
        product.ApplyTo(change);

        // The device's change time and the change itself in one save, so they never disagree.
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<DeviceProductDto?> GetLastProductAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucoseDeviceChanges.AsNoTracking()
            .Where(x => x.MemberId == memberId && x.Kind == kind)
            .Where(GlucoseDeviceChangeMapper.HasProductExpression)
            .OrderByDescending(x => x.ChangedAt).ThenByDescending(x => x.UpdatedAt)
            .Select(GlucoseDeviceChangeMapper.ToProductExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DeviceChangeDto?> GetLatestChangeAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucoseDeviceChanges.AsNoTracking()
            .Where(x => x.MemberId == memberId && x.Kind == kind)
            .OrderByDescending(x => x.ChangedAt).ThenByDescending(x => x.CreatedAt)
            .Select(GlucoseDeviceChangeMapper.ToChangeExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucoseDevices.Where(x => x.MemberId == memberId && x.Kind == kind).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<int> DeleteForMemberAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await dbContext.GlucoseDeviceChanges.Where(x => x.MemberId == memberId).ExecuteDeleteAsync(cancellationToken);
        return await dbContext.GlucoseDevices.Where(x => x.MemberId == memberId).ExecuteDeleteAsync(cancellationToken);
    }
}
