namespace web.Data.Models;

/// <summary>The family's choices for one Google calendar.</summary>
public class CalendarPreference : EntityBase
{
    public const int MaxCalendarIdLength = 1024;

    /// <summary>Google's calendar id, e.g. an e-mail address or "…@group.calendar.google.com". Unique.</summary>
    public string CalendarId { get; set; } = string.Empty;

    public bool Visible { get; set; } = true;

    /// <summary>The family member the calendar belongs to (no foreign key). Null = shared ("Fælles").</summary>
    public Guid? MemberId { get; set; }

    /// <summary>Colour for shared calendars. Member calendars use the member's colour.</summary>
    public MemberColor Color { get; set; } = MemberColor.Stone;
}
