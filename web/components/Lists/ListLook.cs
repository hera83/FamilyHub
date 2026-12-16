using System.Globalization;
using web.Data.Models;
using web.Extensions;
using web.Managers.FamilyLists.Dtos;
using web.Managers.FamilyLists.Rules;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.Households.Dtos;

namespace web.Components.Lists;

/// <summary>How the lists read on the screen: dates, how far a list has come, amounts and the order of the items.</summary>
public static class ListLook
{
    /// <summary>"Lørdag 19. december" – with the year when it is another year than today's. Null without a date.</summary>
    public static string? DateText(DateOnly? date, DateOnly today) => date switch
    {
        null => null,
        { } d when d.Year == today.Year => DanishFormatHelper.LongDate(d),
        { } d => DanishFormatHelper.LongDateWithYear(d),
    };

    /// <summary>"3 af 12 mangler", "Alt er klaret" or "Ingen punkter endnu" – never anything about a locked list.</summary>
    public static string TallyText(FamilyListSummary list) => list switch
    {
        { IsLocked: true, Tally: null } => "Låst med pinkode",
        { Tally: { } tally } => TallyText(tally),
        _ => "",
    };

    public static string TallyText(ListTally tally) => tally switch
    {
        { Items: 0 } => "Ingen punkter endnu",
        { Missing: 0 } => $"Alt er klaret · {Count(tally.Items, "punkt", "punkter")}",
        _ => $"{tally.Missing} af {Count(tally.Items, "punkt", "punkter")} mangler",
    };

    /// <summary>"1 punkt", "3 punkter".</summary>
    public static string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

    /// <summary>
    /// After too many wrong codes: "For mange forkerte koder. Prøv igen om 25 sekunder." Rounded up to whole seconds;
    /// "1 minut", "4:30 minutter".
    /// </summary>
    public static string WaitText(TimeSpan wait)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds));
        var when = seconds < 60 ? Count(seconds, "sekund", "sekunder")
            : seconds % 60 == 0 ? Count(seconds / 60, "minut", "minutter")
            : $"{seconds / 60}:{seconds % 60:00} minutter";
        return $"For mange forkerte koder. Prøv igen om {when}.";
    }

    /// <summary>The section's items to show: as they were added, with the ones that are done sinking to the bottom.</summary>
    public static IReadOnlyList<ListItemDto> Ordered(ListSectionDto section) =>
        [.. section.Items.OrderBy(i => IsDone(section.Kind, i.Status))];

    /// <summary>Ticked off: crossed out on the screen and sunk to the bottom.</summary>
    public static bool IsDone(ListSectionKind kind, ListItemStatus status) =>
        kind == ListSectionKind.Checklist && kind.StatusFor(status) == ListItemStatus.Done;

    /// <summary>What a tap on the item's tick gives: the kind's next status, round again (a checklist: open, done, open …).</summary>
    public static ListItemStatus NextStatus(ListSectionKind kind, ListItemStatus status)
    {
        var statuses = kind.Statuses;
        var index = statuses.ToList().IndexOf(kind.StatusFor(status));
        return statuses[(index + 1) % statuses.Count];
    }

    /// <summary>
    /// An amount as typed: "1.299", "299,95", "299.95" (a point with one or two decimals is a decimal point) or "49 kr.".
    /// Empty is no amount. False when it is not a number.
    /// </summary>
    public static bool TryParseAmount(string? text, out decimal? amount)
    {
        amount = null;
        var clean = (text ?? "").Replace("kr.", "", StringComparison.OrdinalIgnoreCase).Replace("kr", "", StringComparison.OrdinalIgnoreCase)
            .Replace(" ", "").Replace("\u00a0", "");
        if (clean.Length == 0)
        {
            return true;
        }

        if (!clean.Contains(',') && clean.LastIndexOf('.') is var point and >= 0 && clean.Length - point - 1 is 1 or 2)
        {
            clean = clean[..point].Replace(".", "") + "," + clean[(point + 1)..];
        }

        if (!decimal.TryParse(clean, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, DanishFormatHelper.Culture, out var value))
        {
            return false;
        }

        amount = value;
        return true;
    }

    /// <summary>The amount in the item's field: "299,95", "1299".</summary>
    public static string AmountInput(decimal? amount) => amount?.ToString("0.##", DanishFormatHelper.Culture) ?? "";

    /// <summary>The sum of the amounts, or null when no item has one.</summary>
    public static decimal? Sum(IEnumerable<ListItemDto> items)
    {
        var amounts = items.Where(i => i.Amount is not null).Select(i => i.Amount!.Value).ToList();
        return amounts.Count == 0 ? null : amounts.Sum();
    }

    /// <summary>The sum of the whole list, or null when no item has an amount.</summary>
    public static decimal? Sum(FamilyListDto list) => Sum(list.Sections.SelectMany(s => s.Items));

    /// <summary>The member the item is for – null when it is for nobody, a name typed by hand, or a member who has left.</summary>
    public static FamilyMemberDto? Member(ListItemDto item, IReadOnlyList<FamilyMemberDto> members) =>
        item.MemberId is { } id ? members.FirstOrDefault(m => m.Id == id) : null;

    /// <summary>The name the item is for: the member's name, or the name typed by hand ("Mormor"). Empty for nobody.</summary>
    public static string PersonName(ListItemDto item, IReadOnlyList<FamilyMemberDto> members) =>
        Member(item, members)?.Name ?? item.Person;

    /// <summary>The first line of the note, for the item's row. The whole note is in the item's dialog.</summary>
    public static string NotePreview(string note) =>
        note.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
}
