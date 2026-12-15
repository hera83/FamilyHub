namespace web.Managers.SchoolSchedules.Dtos;

/// <summary>One lesson's time on a day – from the fixed timetable or the school's calendar.</summary>
public readonly record struct LessonTime(TimeOnly Start, TimeOnly End);
