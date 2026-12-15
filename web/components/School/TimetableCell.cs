using web.Managers.SchoolSchedules;

namespace web.Components.School;

/// <summary>A tapped lesson in the timetable: which day and which row.</summary>
public sealed record TimetableCell(DayOfWeek Day, SchoolPeriod Period);
