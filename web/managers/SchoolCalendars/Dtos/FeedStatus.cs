using web.Services.SchoolCalendar;

namespace web.Managers.SchoolCalendars.Dtos;

/// <summary>How fresh one schedule's calendar is. The times are in the household's own time zone.</summary>
public sealed record FeedStatus
{
    public static FeedStatus Never { get; } = new();

    public DateTimeOffset? LastSuccess { get; init; }

    public DateTimeOffset? LastAttempt { get; init; }

    public SchoolCalendarProblem Problem { get; init; }
}
