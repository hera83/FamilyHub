using web.Data.Models;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Repositories.GlucoseDevices.Interfaces;

public interface IGlucoseDeviceRepository
{
    /// <summary>Every member's devices, by member and kind.</summary>
    Task<List<GlucoseDeviceDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the device: updates the member's row of that kind, or creates it.</summary>
    Task SaveAsync(GlucoseDeviceDto device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a change in one save: the device (upsert, with its new change time) and a row in <c>GlucoseDeviceChanges</c> with
    /// the time and what the box says (<paramref name="product"/>, null = nothing). With <paramref name="correctsLatest"/> the
    /// device's latest change is corrected instead (time and box), or added when it has none.
    /// </summary>
    Task RegisterChangeAsync(GlucoseDeviceDto device, DeviceProductDto? product, bool correctsLatest, CancellationToken cancellationToken = default);

    /// <summary>What the box said at the member's latest change of that kind that had anything filled in, or null.</summary>
    Task<DeviceProductDto?> GetLastProductAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default);

    /// <summary>The member's latest change of that kind (the device in use now) with its id and what the box said, or null when none.</summary>
    Task<DeviceChangeDto?> GetLatestChangeAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default);

    /// <summary>The member no longer uses the device. False when there was no such row. Its changes are kept.</summary>
    Task<bool> DeleteAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default);

    /// <summary>Deletes every device and every change of the member (the member is removed). Returns how many devices there were.</summary>
    Task<int> DeleteForMemberAsync(Guid memberId, CancellationToken cancellationToken = default);
}
