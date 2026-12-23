using web.Data.Models;
using web.Infrastructure.Time;
using web.Managers.GlucoseDevices.Dtos;
using web.Managers.GlucoseDevices.Interfaces;
using web.Managers.GlucoseDevices.Rules;
using web.Repositories.GlucoseDevices.Dtos;
using web.Repositories.GlucoseDevices.Interfaces;

namespace web.Managers.GlucoseDevices;

// Singleton (the project's deviation 4): one copy of the devices for every screen, written under one lock and replaced as a whole,
// so readers never see half a change.
public class GlucoseDeviceManager(
    IGlucoseDeviceRepository deviceRepository,
    IHubClock clock,
    ILogger<GlucoseDeviceManager> logger) : IGlucoseDeviceManager
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private volatile IReadOnlyDictionary<(Guid MemberId, GlucoseDeviceKind Kind), GlucoseDeviceDto> devices =
        new Dictionary<(Guid, GlucoseDeviceKind), GlucoseDeviceDto>();

    public event Action? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var saved = await deviceRepository.GetAllAsync(cancellationToken);
            devices = saved.ToDictionary(x => (x.MemberId, x.Kind));
        }
        finally
        {
            gate.Release();
        }
    }

    public IReadOnlyList<GlucoseDeviceDto> GetDevices(Guid memberId)
    {
        var current = devices;
        return [.. GlucoseDeviceRules.All.Select(kind => current.GetValueOrDefault((memberId, kind))).OfType<GlucoseDeviceDto>()];
    }

    public GlucoseDeviceDto? GetDevice(Guid memberId, GlucoseDeviceKind kind) => devices.GetValueOrDefault((memberId, kind));

    public async Task<GlucoseDeviceDto?> SetUsedAsync(Guid memberId, GlucoseDeviceKind kind, bool used, CancellationToken cancellationToken = default)
    {
        GlucoseDeviceDto? removed = null;
        var changed = await WriteAsync(async current =>
        {
            var existing = current.GetValueOrDefault((memberId, kind));
            if (used == (existing is not null))
            {
                return false;
            }

            if (used)
            {
                var device = new GlucoseDeviceDto { MemberId = memberId, Kind = kind, IntervalDays = kind.DefaultIntervalDays };
                await deviceRepository.SaveAsync(device, cancellationToken);
                current[(memberId, kind)] = device;
            }
            else
            {
                await deviceRepository.DeleteAsync(memberId, kind, cancellationToken);
                current.Remove((memberId, kind));
                removed = existing;
            }

            return true;
        }, cancellationToken);

        return changed ? removed : null;
    }

    public Task RestoreAsync(GlucoseDeviceDto device, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(device);
        var restored = device with { IntervalDays = GlucoseDeviceRules.ClampInterval(device.IntervalDays) };
        return WriteAsync(async current =>
        {
            await deviceRepository.SaveAsync(restored, cancellationToken);
            current[(restored.MemberId, restored.Kind)] = restored;
            return true;
        }, cancellationToken);
    }

    public async Task<bool> SetIntervalAsync(Guid memberId, GlucoseDeviceKind kind, int days, CancellationToken cancellationToken = default)
    {
        var used = false;
        await WriteAsync(async current =>
        {
            if (current.GetValueOrDefault((memberId, kind)) is not { } existing)
            {
                return false;
            }

            used = true;
            var device = existing with { IntervalDays = GlucoseDeviceRules.ClampInterval(days) };
            if (device == existing)
            {
                return false;
            }

            await deviceRepository.SaveAsync(device, cancellationToken);
            current[(memberId, kind)] = device;
            return true;
        }, cancellationToken);

        return used;
    }

    public async Task<DeviceChangeResult> RegisterChangeAsync(
        Guid memberId, GlucoseDeviceKind kind, DateTimeOffset changedAt, DeviceProductDto? product = null,
        CancellationToken cancellationToken = default)
    {
        var now = clock.Now;
        if (changedAt > now + GlucoseDeviceRules.FutureTolerance)
        {
            return DeviceChangeResult.InFuture;
        }

        if (!GlucoseDeviceProducts.IsValid(product))
        {
            return DeviceChangeResult.InvalidProduct;
        }

        // A little ahead counts as now, so the count never starts later than the change.
        var at = (changedAt > now ? now : changedAt).ToUniversalTime();
        var box = GlucoseDeviceProducts.Clean(product);
        var result = DeviceChangeResult.NotUsed;
        await WriteAsync(async current =>
        {
            if (current.GetValueOrDefault((memberId, kind)) is not { } existing)
            {
                return false;
            }

            // A time that is not later than the latest change puts that change right (a wrong time is corrected by registering
            // again with an earlier one). A later time is always a new one, also a few hours on: a sensor that failed early.
            var correctsLatest = existing.ChangedAt is { } latest && at <= latest;
            var device = existing with { ChangedAt = at };
            await deviceRepository.RegisterChangeAsync(device, box, correctsLatest, cancellationToken);
            current[(memberId, kind)] = device;
            result = DeviceChangeResult.Registered;
            return true;
        }, cancellationToken);

        return result;
    }

    public Task<DeviceProductDto?> GetLastProductAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default) =>
        deviceRepository.GetLastProductAsync(memberId, kind, cancellationToken);

    public Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default) =>
        WriteAsync(async current =>
        {
            await deviceRepository.DeleteForMemberAsync(memberId, cancellationToken);
            var removed = 0;
            foreach (var kind in GlucoseDeviceRules.All)
            {
                removed += current.Remove((memberId, kind)) ? 1 : 0;
            }

            return removed > 0;
        }, cancellationToken);

    // Runs one change under the lock on a copy, which replaces the devices when the change is saved. Raises Changed when it changed anything.
    private async Task<bool> WriteAsync(
        Func<Dictionary<(Guid MemberId, GlucoseDeviceKind Kind), GlucoseDeviceDto>, Task<bool>> change, CancellationToken cancellationToken)
    {
        bool changed;
        await gate.WaitAsync(cancellationToken);
        try
        {
            var copy = new Dictionary<(Guid MemberId, GlucoseDeviceKind Kind), GlucoseDeviceDto>(devices);
            changed = await change(copy);
            if (changed)
            {
                devices = copy;
            }
        }
        finally
        {
            gate.Release();
        }

        if (changed)
        {
            Notify();
        }

        return changed;
    }

    private void Notify()
    {
        if (Changed is not { } handlers)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList().Cast<Action>())
        {
            try
            {
                handler();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Glucose device change subscriber failed");
            }
        }
    }
}
