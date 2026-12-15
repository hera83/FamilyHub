using web.Repositories.CalendarSnapshots.Dtos;

namespace web.Components.Calendar;

/// <summary>A timed event placed in the day view's time grid.</summary>
/// <param name="StartMinute">Minutes after midnight where the block starts on this day.</param>
/// <param name="EndMinute">Minutes after midnight where it ends on this day (1440 = midnight).</param>
/// <param name="Lane">Column within a group of overlapping events (0-based).</param>
/// <param name="Lanes">Number of columns the group needs.</param>
public sealed record PositionedEvent(CalendarEventDto Event, int StartMinute, int EndMinute, int Lane, int Lanes);
