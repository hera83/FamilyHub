using web.Data.Models;
using web.Managers.Calendars.Dtos;
using web.Repositories.CalendarSnapshots.Dtos;
using web.Repositories.Households.Dtos;

namespace web.Components.Calendar;

/// <summary>A column in the day view: one family member, or the shared calendars.</summary>
public sealed record DayColumn(string Key, string Label, FamilyMemberDto? Member, MemberColor Color, IReadOnlyList<CalendarEventDto> Events);
