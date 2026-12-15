namespace web.Data.Models;

/// <summary>
/// The local copy of the calendars and events around today, so the screen shows the calendar at once, also after a restart
/// without internet. One row. <see cref="Content"/> is JSON: the copy is always read and replaced as a whole.
/// </summary>
public class CalendarSnapshot : EntityBase
{
    public const int MaxContentLength = 64 * 1024 * 1024;

    public string Content { get; set; } = string.Empty;
}
