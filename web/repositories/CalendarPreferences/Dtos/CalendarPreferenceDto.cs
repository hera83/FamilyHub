using web.Data.Models;

namespace web.Repositories.CalendarPreferences.Dtos;

/// <summary>The family's choices for one Google calendar.</summary>
public sealed record CalendarPreferenceDto
{
    public required string CalendarId { get; init; }

    public bool Visible { get; init; } = true;

    /// <summary>The family member the calendar belongs to. Null = shared ("Fælles").</summary>
    public Guid? MemberId { get; init; }

    /// <summary>Colour for shared calendars. Member calendars use the member's colour.</summary>
    public MemberColor Color { get; init; } = MemberColor.Stone;
}
