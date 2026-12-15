using web.Managers.SchoolCalendars.Rules;
using web.Repositories.SchoolCalendarCaches.Dtos;
using web.Repositories.SchoolSchedules.Dtos;

namespace web.Managers.SchoolSchedules.Dtos;

/// <summary>A lesson from the school's calendar as the details dialog shows it – with its change, if not yet marked as seen.</summary>
public sealed record CalendarLesson(FeedEventDto Lesson, FeedChangeDto? Change)
{
    /// <summary>What "Skjul" and the note are saved on.</summary>
    public LessonAdjustmentDto Target => LessonAdjustmentDto.ForLesson(Lesson);
}
