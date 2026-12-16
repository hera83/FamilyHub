using System.Text.RegularExpressions;
using web.Data.Models;
using web.Extensions;
using web.Managers.FamilyLists.Dtos;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.Households.Dtos;

namespace web.Managers.FamilyLists.Rules;

/// <summary>The lists' rules as pure functions – limits, cleaning, PIN codes, tallies, copies and order. Unit-tested.</summary>
public static partial class FamilyListRules
{
    /// <summary>Most sections in one list (three show side by side on the kitchen screen).</summary>
    public const int MaxSections = 8;

    /// <summary>Most items in one list, all sections together.</summary>
    public const int MaxItems = 500;

    /// <summary>Highest amount on an item, in kroner.</summary>
    public const decimal MaxAmount = 10_000_000m;

    /// <summary>Most people on one guest line ("Familien Hansen", 5).</summary>
    public const int MaxCount = 99;

    /// <summary>A list's PIN code is exactly this many digits – a child lock, not a password.</summary>
    public const int PinLength = 4;

    /// <summary>The master PIN in Lists:MasterPin is 4 to 8 digits.</summary>
    public const int MinMasterPinLength = 4;

    public const int MaxMasterPinLength = 8;

    /// <summary>Wrong codes in a row before the screens must wait.</summary>
    public const int FreeAttempts = 5;

    /// <summary>The first wait; it doubles with each further wrong code …</summary>
    public static readonly TimeSpan FirstWait = TimeSpan.FromSeconds(30);

    /// <summary>… up to this.</summary>
    public static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(5);

    /// <summary>An unlocked list locks again after this at the latest, even if the screen never leaves it.</summary>
    public static readonly TimeSpan AccessLifetime = TimeSpan.FromHours(12);

    /// <summary>A screen locks an unlocked list again after this long without a touch, a key or the mouse on that screen.</summary>
    public static readonly TimeSpan IdleLock = TimeSpan.FromMinutes(2);

    /// <summary>Added to a copy's name.</summary>
    public const string CopySuffix = " (kopi)";

    /// <summary>The home card shows lists with a date from today and this many days ahead …</summary>
    public const int UpcomingDays = 14;

    /// <summary>… at most this many.</summary>
    public const int MaxUpcoming = 3;

    /// <summary>
    /// A list's name: single spaces, a capital first letter (unless the first word already has one, as in "iPad"), at most
    /// 60 characters. Null when nothing is left.
    /// </summary>
    public static string? CleanName(string? name) => CleanLine(name, FamilyList.MaxNameLength);

    /// <summary>A section's name, as <see cref="CleanName"/> with at most 40 characters.</summary>
    public static string? CleanSectionName(string? name) => CleanLine(name, ListSection.MaxNameLength);

    /// <summary>An item's text, as <see cref="CleanName"/> with at most 200 characters.</summary>
    public static string? CleanText(string? text) => CleanLine(text, ListItem.MaxTextLength);

    /// <summary>A person typed freely ("mormor" → "Mormor"), at most 40 characters. Empty when nothing is left.</summary>
    public static string CleanPerson(string? person) => CleanLine(person, ListItem.MaxPersonLength) ?? "";

    /// <summary>
    /// A note keeps its lines: each line trimmed at the end, at most one empty line in a row, no empty lines first or last,
    /// at most 1000 characters. Empty when nothing is left.
    /// </summary>
    public static string CleanNote(string? note)
    {
        var lines = (note ?? "").ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd());
        var text = ExtraEmptyLines().Replace(string.Join('\n', lines), "\n\n").Trim('\n', ' ', '\t');
        return Limit(text, ListItem.MaxNoteLength);
    }

    /// <summary>An amount is 0–10.000.000 kr. (or none).</summary>
    public static bool IsValidAmount(decimal? amount) => amount is null or (>= 0 and <= MaxAmount);

    /// <summary>Rounded to øre.</summary>
    public static decimal? RoundAmount(decimal? amount) => amount is { } a ? Math.Round(a, 2, MidpointRounding.AwayFromZero) : null;

    /// <summary>1–99 people on a guest line; everything else counts 1.</summary>
    public static int CleanCount(int count, ListSectionKind kind) => kind.HasCount ? Math.Clamp(count, 1, MaxCount) : 1;

    /// <summary>Exactly 4 digits.</summary>
    public static bool IsValidPin(string? pin) => pin is { Length: PinLength } && pin.All(char.IsAsciiDigit);

    /// <summary>4–8 digits. An empty or invalid master PIN means "Glemt koden?" cannot be used.</summary>
    public static bool IsValidMasterPin(string? pin) =>
        pin is { Length: >= MinMasterPinLength and <= MaxMasterPinLength } && pin.All(char.IsAsciiDigit);

    /// <summary>
    /// How long the screens must wait after <paramref name="failures"/> wrong codes in a row: nothing for the first 4,
    /// 30 seconds after the 5th, then doubled for each one up to 5 minutes.
    /// </summary>
    public static TimeSpan? PinWait(int failures)
    {
        if (failures < FreeAttempts)
        {
            return null;
        }

        var doublings = Math.Min(failures - FreeAttempts, 10);
        var wait = FirstWait * Math.Pow(2, doublings);
        return wait < MaxWait ? wait : MaxWait;
    }

    /// <summary>Items and how many still need something (see <see cref="ListTally"/>).</summary>
    public static ListTally Tally(FamilyListDto list) => new(
        list.Sections.Sum(s => s.Items.Count),
        list.Sections.Sum(s => s.Items.Count(i => s.Kind.IsMissing(i.Status))),
        list.Sections.Where(s => s.Kind == ListSectionKind.Wishes).Sum(s => s.Items.Count));

    /// <summary>All the list's items, all sections together.</summary>
    public static int ItemCount(FamilyListDto list) => list.Sections.Sum(s => s.Items.Count);

    /// <summary>Another section fits (at most 8).</summary>
    public static bool CanAddSection(FamilyListDto list) => list.Sections.Count < MaxSections;

    /// <summary>Another item fits (at most 500 in the list).</summary>
    public static bool CanAddItem(FamilyListDto list) => ItemCount(list) < MaxItems;

    /// <summary>"Julefrokost 2026 (kopi)", cut so it stays within 60 characters.</summary>
    public static string CopyName(string name) =>
        Limit(name, FamilyList.MaxNameLength - CopySuffix.Length) + CopySuffix;

    /// <summary>
    /// A new list like <paramref name="list"/>: same sections and items with new ids, every status back to the start, no date,
    /// not archived, and the name with "(kopi)". Whether it is locked is up to the caller (it keeps the original's code).
    /// </summary>
    public static FamilyListDto Copy(FamilyListDto list) => new()
    {
        Name = CopyName(list.Name),
        IsLocked = list.IsLocked,
        Sections =
        [
            .. list.Sections.Select(s => new ListSectionDto
            {
                Name = s.Name,
                Kind = s.Kind,
                Items = [.. s.Items.Select(i => i with { Id = Guid.CreateVersion7(), Status = s.Kind.DefaultStatus, CreatedAt = default })],
            }),
        ],
    };

    /// <summary>The overview: active lists by date (the next first, lists without a date last) and name; archived lists newest first.</summary>
    public static IReadOnlyList<FamilyListSummary> OverviewOrder(IEnumerable<FamilyListSummary> lists)
    {
        var names = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);
        var all = lists.ToList();
        return
        [
            .. all.Where(l => !l.IsArchived).OrderBy(l => l.Date is null).ThenBy(l => l.Date).ThenBy(l => l.Name, names),
            .. all.Where(l => l.IsArchived).OrderByDescending(l => l.ArchivedAt).ThenBy(l => l.Name, names),
        ];
    }

    /// <summary>
    /// The home card "Lister": active lists with a date from <paramref name="today"/> to <see cref="UpcomingDays"/> days ahead,
    /// the nearest first (then by name), at most <see cref="MaxUpcoming"/>. Archived lists and lists without a date never show.
    /// </summary>
    public static IReadOnlyList<FamilyListSummary> Upcoming(IEnumerable<FamilyListSummary> lists, DateOnly today)
    {
        var names = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);
        var last = today.AddDays(UpcomingDays);
        return
        [
            .. lists
                .Where(l => !l.IsArchived && l.Date is { } date && date >= today && date <= last)
                .OrderBy(l => l.Date).ThenBy(l => l.Name, names)
                .Take(MaxUpcoming),
        ];
    }

    /// <summary>
    /// "Fra ønskeliste": the wishes on the lists that are neither locked nor archived, in the overview's order. A locked list's
    /// wishes never show, and lists without wishes are left out.
    /// </summary>
    public static IReadOnlyList<WishList> WishLists(IEnumerable<FamilyListDto> lists)
    {
        var names = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);
        return
        [
            .. lists
                .Where(l => !l.IsLocked && l.ArchivedAt is null)
                .OrderBy(l => l.Date is null).ThenBy(l => l.Date).ThenBy(l => l.Name, names)
                .Select(l => new WishList(l.Id, l.Name, [.. l.Sections.Where(s => s.Kind == ListSectionKind.Wishes).SelectMany(s => s.Items)]))
                .Where(w => w.Wishes.Count > 0),
        ];
    }

    /// <summary>
    /// A section's items as they are shown and printed: as they were added, with ticked-off items and wrapped gifts sinking to the
    /// bottom. Guests and wishes stay in the order they were written.
    /// </summary>
    public static IReadOnlyList<ListItemDto> Ordered(ListSectionDto section) =>
        [.. section.Items.OrderBy(i => section.Kind.SinksToBottom(i.Status))];

    /// <summary>The sum of the amounts, or null when no item has one.</summary>
    public static decimal? Sum(IEnumerable<ListItemDto> items)
    {
        var amounts = items.Where(i => i.Amount is not null).Select(i => i.Amount!.Value).ToList();
        return amounts.Count == 0 ? null : amounts.Sum();
    }

    /// <summary>The sum of the whole list, or null when no item has an amount.</summary>
    public static decimal? Sum(FamilyListDto list) => Sum(list.Sections.SelectMany(s => s.Items));

    /// <summary>
    /// Gifts: what is spent on each recipient, by name with gifts for nobody ("Uden modtager") last. Only when the gifts with a
    /// price are for more than one – otherwise the section's sum says it all.
    /// </summary>
    public static IReadOnlyList<RecipientSum> SumsByRecipient(ListSectionDto section, IReadOnlyList<FamilyMemberDto> members)
    {
        if (section.Kind != ListSectionKind.Gifts)
        {
            return [];
        }

        var names = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);
        var sums = section.Items
            .Where(i => i.Amount is not null)
            .GroupBy(i => ListTexts.PersonName(i, members), names)
            .Select(g => new RecipientSum(g.Key, g.Sum(i => i.Amount!.Value)))
            .ToList();
        return sums.Count < 2
            ? []
            : [.. sums.OrderBy(s => s.Name.Length == 0).ThenBy(s => s.Name, names).Select(s => s.Name.Length == 0 ? s with { Name = "Uden modtager" } : s)];
    }

    /// <summary>At most <paramref name="max"/> characters, without a trailing space.</summary>
    public static string Limit(string text, int max) => text.Length <= max ? text : text[..max].TrimEnd();

    private static string? CleanLine(string? text, int max)
    {
        var line = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (line.Length == 0)
        {
            return null;
        }

        // "mælk" becomes "Mælk", but "iPad" and "eBay-gavekort" stay as typed.
        line = Limit(line, max);
        return line.Split(' ')[0].Any(char.IsUpper) ? line : DanishFormatHelper.Capitalize(line);
    }

    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex ExtraEmptyLines();
}
