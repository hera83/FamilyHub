using web.Repositories.CalendarSnapshots.Dtos;

namespace web.Repositories.CalendarSnapshots.Interfaces;

public interface ICalendarSnapshotRepository
{
    /// <summary>The local copy, or null when none has been saved yet.</summary>
    Task<CalendarSnapshotDto?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces the local copy.</summary>
    Task SaveAsync(CalendarSnapshotDto snapshot, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
