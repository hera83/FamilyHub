namespace web.Managers.SchoolSchedules.Dtos;

/// <summary>Which day the home screen card talks about.</summary>
public readonly record struct SchoolWidgetDay(DateOnly Date, bool IsToday);
