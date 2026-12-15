namespace web.Repositories.SchoolCalendarCaches.Dtos;

/// <summary>
/// A lesson from the school's calendar, in the household's own time (Copenhagen) as it was fetched – never converted to UTC,
/// because the keys of hidden lessons and notes are made from the title and the start.
/// </summary>
/// <param name="Key">The feed's key for the lesson (its UID and occurrence) – null in caches from before it existed.</param>
/// <param name="Description">The calendar's description – shown when the lesson is tapped (<c>LessonDetails</c>).</param>
public sealed record FeedEventDto(DateTime Start, DateTime End, string Title, string? Location, string? Key = null, string? Description = null);
