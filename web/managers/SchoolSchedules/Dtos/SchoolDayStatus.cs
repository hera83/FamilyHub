namespace web.Managers.SchoolSchedules.Dtos;

/// <param name="At">BeforeFirst: when the first lesson starts. Break: when the next one starts. InLesson: when the day ends.</param>
public readonly record struct SchoolDayStatus(SchoolDayState State, TimeOnly? At = null);
