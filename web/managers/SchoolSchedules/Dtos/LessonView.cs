using web.Repositories.SchoolCalendarCaches.Dtos;
using web.Repositories.SchoolSchedules.Dtos;

namespace web.Managers.SchoolSchedules.Dtos;

/// <summary>What one cell shows in a given week.</summary>
/// <param name="Subject">This week's subject – null when the lesson is free this week.</param>
/// <param name="Note">"Lokale 64", "Husk idrætstøj".</param>
/// <param name="Alternates">The subject changes between odd and even weeks.</param>
/// <param name="NextWeekSubject">Next week's subject when it alternates – null if free.</param>
/// <param name="Time">From a calendar: the lesson's own time when it differs from the row ("13:00–14:00").</param>
/// <param name="More">From a calendar: further lessons in the same row ("+1 mere").</param>
/// <param name="Change">From a calendar: the lesson changed since it was last marked as seen – a cancelled one is shown struck through.</param>
public sealed record LessonView(
    SchoolSubjectDto? Subject, string? Note, bool Alternates, SchoolSubjectDto? NextWeekSubject, string? Time = null, int More = 0, FeedChangeKind? Change = null)
{
    public static LessonView Empty { get; } = new(null, null, false, null);

    public bool IsEmpty => Subject is null && Note is null && !Alternates;
}
