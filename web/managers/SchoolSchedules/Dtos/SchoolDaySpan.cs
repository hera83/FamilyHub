namespace web.Managers.SchoolSchedules.Dtos;

/// <summary>The first and last lesson of a day.</summary>
public readonly record struct SchoolDaySpan(TimeOnly Start, TimeOnly End);
