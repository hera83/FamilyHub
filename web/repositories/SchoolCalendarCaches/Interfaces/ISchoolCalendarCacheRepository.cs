using web.Repositories.SchoolCalendarCaches.Dtos;

namespace web.Repositories.SchoolCalendarCaches.Interfaces;

public interface ISchoolCalendarCacheRepository
{
    /// <summary>Every schedule's fetched lessons.</summary>
    Task<IReadOnlyList<SchoolCalendarCacheDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves one schedule's fetched lessons, replacing what was saved for it before.</summary>
    Task SaveAsync(SchoolCalendarCacheDto cache, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
