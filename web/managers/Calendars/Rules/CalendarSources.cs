using web.Repositories.CalendarSnapshots.Dtos;
using web.Repositories.GoogleAccounts.Dtos;

namespace web.Managers.Calendars.Rules;

public static class CalendarSources
{
    /// <summary>The same calendar can be visible from both parents' accounts. Keep one, preferably one that may write.</summary>
    public static IReadOnlyList<CalendarSourceDto> Merge(IEnumerable<CalendarSourceDto> sources, IReadOnlyList<GoogleAccountDto> accounts)
    {
        var accountOrder = accounts.Select(a => a.GoogleUserId).ToList();
        return
        [
            .. sources
                .GroupBy(s => s.Id, StringComparer.Ordinal)
                .Select(g => g
                    .OrderByDescending(s => s.CanWrite)
                    .ThenByDescending(s => s.IsPrimary)
                    .ThenBy(s => accountOrder.IndexOf(s.AccountId))
                    .First()),
        ];
    }
}
