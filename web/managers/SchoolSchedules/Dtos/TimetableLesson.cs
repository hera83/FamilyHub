using web.Repositories.SchoolSchedules.Dtos;

namespace web.Managers.SchoolSchedules.Dtos;

/// <summary>A lesson in the fixed timetable on one date, as the details dialog shows it.</summary>
/// <param name="Target">The lesson on its date – its title is the subject.</param>
/// <param name="TimetableNote">The note set in the settings ("Lokale 64") – the same every week.</param>
public sealed record TimetableLesson(LessonAdjustmentDto Target, string? TimetableNote);
