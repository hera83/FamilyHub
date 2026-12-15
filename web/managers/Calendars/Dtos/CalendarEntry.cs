using web.Data.Models;
using web.Repositories.CalendarPreferences.Dtos;
using web.Repositories.CalendarSnapshots.Dtos;
using web.Repositories.Households.Dtos;

namespace web.Managers.Calendars.Dtos;

/// <summary>A calendar as the screens show it: source, choices and family member, resolved by <see cref="Rules.CalendarOwners"/>.</summary>
public sealed record CalendarEntry(CalendarSourceDto Source, CalendarPreferenceDto Preference, FamilyMemberDto? Member)
{
    public string Id => Source.Id;

    public string Name => Source.Name;

    public bool Visible => Preference.Visible;

    public bool CanWrite => Source.CanWrite;

    public MemberColor Color => Member?.Color ?? Preference.Color;

    /// <summary>"Charlotte" or "Fælles".</summary>
    public string OwnerLabel => Member?.Name ?? "Fælles";
}
