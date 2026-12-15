namespace web.Repositories.SchoolCalendarCaches.Dtos;

/// <summary>
/// The last fetched lessons of one schedule's calendar link, so the timetable shows them at once after a restart or while the
/// school's server is down. Always read and saved as a whole.
/// </summary>
public sealed record SchoolCalendarCacheDto
{
    /// <summary>The schedule (its id) the lessons belong to.</summary>
    public Guid ScheduleId { get; init; }

    /// <summary>When the lessons were fetched, in UTC.</summary>
    public DateTime FetchedAt { get; init; }

    /// <summary>The lessons, oldest first, in the household's own time.</summary>
    public IReadOnlyList<FeedEventDto> Events { get; init; } = [];

    /// <summary>Changes nobody has marked as seen yet.</summary>
    public IReadOnlyList<FeedChangeDto> Changes { get; init; } = [];

    /// <summary>A fingerprint of the address the lessons came from (never the link itself, which holds a private key).</summary>
    public string? Source { get; init; }
}
