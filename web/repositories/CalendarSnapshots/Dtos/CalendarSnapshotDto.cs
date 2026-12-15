namespace web.Repositories.CalendarSnapshots.Dtos;

/// <summary>The local copy of the calendars and the events in a window of months around today.</summary>
public sealed record CalendarSnapshotDto
{
    public static CalendarSnapshotDto Empty { get; } = new();

    /// <summary>First day of the window (the first of a month).</summary>
    public DateOnly WindowStart { get; init; }

    /// <summary>First day after the window.</summary>
    public DateOnly WindowEnd { get; init; }

    /// <summary>When Google last answered (the household's time with offset). Null = never.</summary>
    public DateTimeOffset? LastSuccess { get; init; }

    public IReadOnlyList<CalendarSourceDto> Sources { get; init; } = [];

    public IReadOnlyList<CalendarEventDto> Events { get; init; } = [];
}
