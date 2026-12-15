namespace web.Managers.Calendars.Dtos;

/// <summary>An appointment as filled in on the screen: a new one ("Tilføj aftale") or the changes to one ("Ret aftale").</summary>
public sealed record CalendarEventDraft
{
    public required string CalendarId { get; init; }

    public required string Title { get; init; }

    public required DateOnly Date { get; init; }

    public bool IsAllDay { get; init; }

    /// <summary>Start time for timed events.</summary>
    public TimeOnly StartTime { get; init; }

    /// <summary>Length for timed events.</summary>
    public TimeSpan Duration { get; init; } = TimeSpan.FromHours(1);

    /// <summary>Number of days for all-day events.</summary>
    public int Days { get; init; } = 1;
}
