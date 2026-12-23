using web.Data.Models;
using web.Managers.GlucoseDevices.Dtos;
using web.Repositories.GlucoseDevices.Dtos;

namespace web.Managers.GlucoseDevices.Interfaces;

/// <summary>
/// The sensors and infusion sets of the glucose API's members for every screen (singleton): which ones each member uses, how many
/// days they last and when they were changed. Every row is kept in memory and read from app.db at start-up. The family's own data:
/// nothing here comes from or goes to the glucose API. The rules (time left, status, texts) are in <c>Rules/GlucoseDeviceRules</c>.
/// </summary>
public interface IGlucoseDeviceManager
{
    /// <summary>Raised after a device changed. May come from any thread: use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>Reads every device from app.db. Called once at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>The devices the member uses, sensor first. Empty when none.</summary>
    IReadOnlyList<GlucoseDeviceDto> GetDevices(Guid memberId);

    /// <summary>The member's device of that kind, or null when the member does not use it.</summary>
    GlucoseDeviceDto? GetDevice(Guid memberId, GlucoseDeviceKind kind);

    /// <summary>
    /// Switches the device on (with the kind's standard interval and no change registered) or off. Returns the device that was
    /// switched off, so the screen can undo it with <see cref="RestoreAsync"/>, otherwise null.
    /// </summary>
    Task<GlucoseDeviceDto?> SetUsedAsync(Guid memberId, GlucoseDeviceKind kind, bool used, CancellationToken cancellationToken = default);

    /// <summary>Puts a device back as it was (undo of switching it off).</summary>
    Task RestoreAsync(GlucoseDeviceDto device, CancellationToken cancellationToken = default);

    /// <summary>How many days the device lasts, kept within 1-30. False when the member does not use it.</summary>
    Task<bool> SetIntervalAsync(Guid memberId, GlucoseDeviceKind kind, int days, CancellationToken cancellationToken = default);

    /// <summary>
    /// The device was changed at <paramref name="changedAt"/>, which starts the count again. Up to a quarter of an hour ahead counts
    /// as now; further ahead is <see cref="DeviceChangeResult.InFuture"/>. The change is kept with what the box says
    /// (<paramref name="product"/>, cleaned; "Fremstillet" after "Holdbarhed" is <see cref="DeviceChangeResult.InvalidProduct"/>).
    /// A time that is not later than the latest change corrects that change instead of adding one.
    /// </summary>
    Task<DeviceChangeResult> RegisterChangeAsync(
        Guid memberId, GlucoseDeviceKind kind, DateTimeOffset changedAt, DeviceProductDto? product = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// What the box said at the member's latest change of that kind that had anything filled in, or null. "Skiftet" starts with it,
    /// because the sensors from the hospital are usually from the same lot.
    /// </summary>
    Task<DeviceProductDto?> GetLastProductAsync(Guid memberId, GlucoseDeviceKind kind, CancellationToken cancellationToken = default);

    /// <summary>Forgets every device of a member that is removed from the glucose API.</summary>
    Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default);
}
