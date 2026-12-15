using web.Services.SchoolCalendar.Dtos.Events;

namespace web.Services.SchoolCalendar.Interfaces;

public interface ISchoolCalendarService
{
    /// <summary>
    /// Downloads the iCalendar file at <paramref name="address"/> and returns the timed events that overlap
    /// [<paramref name="from"/>, <paramref name="to"/>), oldest first. Throws <see cref="SchoolCalendarException"/>.
    /// </summary>
    /// <param name="fallbackZone">For floating times and unknown time zones in the file – the household's time zone.</param>
    Task<IReadOnlyList<IcsEventDto>> GetEventsAsync(Uri address, DateTimeOffset from, DateTimeOffset to, TimeZoneInfo fallbackZone, CancellationToken cancellationToken = default);
}
