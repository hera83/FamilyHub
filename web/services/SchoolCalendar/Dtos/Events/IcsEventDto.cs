namespace web.Services.SchoolCalendar.Dtos.Events;

/// <summary>One timed event from an iCalendar feed (a single occurrence – repeating events are already expanded).</summary>
/// <param name="Key">
/// Stays the same when the lesson is moved or renamed, so a change can be told from "cancelled + new": the UID – plus the
/// original start for one occurrence of a repeating event. Null when the feed has no UIDs.
/// </param>
/// <param name="Description">The event's description with its line breaks (shown by the school page's lesson dialog) – null when empty.</param>
public sealed record IcsEventDto(DateTimeOffset Start, DateTimeOffset End, string Title, string? Location, string? Key = null, string? Description = null);
