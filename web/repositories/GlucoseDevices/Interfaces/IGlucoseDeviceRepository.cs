using web.Data.Models;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Repositories.GlucoseDevices.Interfaces;

public interface IGlucoseDeviceRepository
{
    /// <summary>Every member's devices, by member and kind.</summary>
    Task<List<GlucoseDeviceDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the device: updates the member's row of that kind, or creates it.</summary>
    Task SaveAsync(GlucoseDeviceDto device, CancellationToken cancellationToken = default);

    /// <summary>The member no longer uses the device. False when there was no such row.</summary>
    Task<bool> DeleteAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default);

    /// <summary>Deletes every device of the member (the member is removed). Returns how many there were.</summary>
    Task<int> DeleteForMemberAsync(Guid memberId, CancellationToken cancellationToken = default);
}
