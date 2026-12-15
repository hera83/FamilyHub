using web.Repositories.CalendarPreferences.Dtos;

namespace web.Repositories.CalendarPreferences.Interfaces;

public interface ICalendarPreferenceRepository
{
    /// <summary>The choices for every calendar seen so far, in the order they were found.</summary>
    Task<List<CalendarPreferenceDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds or updates the choices for each calendar (by <see cref="CalendarPreferenceDto.CalendarId"/>) in one save. Others stay.</summary>
    Task SaveAsync(IEnumerable<CalendarPreferenceDto> preferences, CancellationToken cancellationToken = default);

    Task<bool> AnyAsync(CancellationToken cancellationToken = default);
}
