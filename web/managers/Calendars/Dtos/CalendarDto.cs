using web.Repositories.CalendarPreferences.Dtos;
using web.Repositories.CalendarSnapshots.Dtos;

namespace web.Managers.Calendars.Dtos;

/// <summary>A calendar from a connected account with the family's choices for it.</summary>
public sealed record CalendarDto(CalendarSourceDto Source, CalendarPreferenceDto Preference)
{
    public string Id => Source.Id;

    public bool Visible => Preference.Visible;
}
