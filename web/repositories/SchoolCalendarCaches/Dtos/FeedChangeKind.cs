namespace web.Repositories.SchoolCalendarCaches.Dtos;

public enum FeedChangeKind
{
    /// <summary>A new lesson.</summary>
    Added,

    /// <summary>Same lesson, other time (or day).</summary>
    Moved,

    /// <summary>Same time, other place or name.</summary>
    Changed,

    /// <summary>The lesson is gone from the calendar.</summary>
    Cancelled,
}
