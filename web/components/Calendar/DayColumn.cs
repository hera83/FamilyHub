using web.Managers.Calendars;
using web.Managers.Households;

namespace web.Components.Calendar;

/// <summary>A column in the day view: one family member, or the shared calendars.</summary>
public sealed record DayColumn(string Key, string Label, FamilyMember? Member, MemberColor Color, IReadOnlyList<CalendarEvent> Events);
