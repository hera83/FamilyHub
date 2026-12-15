using web.Extensions;
using web.Managers.Calendars.Dtos;
using web.Repositories.Households.Dtos;

namespace web.Managers.Calendars.Rules;

/// <summary>
/// Joins the calendars with the household's members. The screens do it, because the calendar does not read the household's manager
/// (managers do not call each other).
/// </summary>
public static class CalendarOwners
{
    /// <summary>Family members' calendars first (in household order), then shared ones, each by name.</summary>
    public static IReadOnlyList<CalendarEntry> Resolve(IEnumerable<CalendarDto> calendars, IReadOnlyList<FamilyMemberDto> members)
    {
        var positions = new Dictionary<Guid, int>();
        for (var index = 0; index < members.Count; index++)
        {
            positions.TryAdd(members[index].Id, index);
        }

        return
        [
            .. calendars
                .Select(calendar =>
                {
                    var member = calendar.Preference.MemberId is { } id ? members.FirstOrDefault(m => m.Id == id) : null;
                    return new CalendarEntry(calendar.Source, calendar.Preference, member);
                })
                .OrderBy(c => c.Member is { } m ? positions[m.Id] : int.MaxValue)
                .ThenBy(c => c.Name, StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true)),
        ];
    }
}
