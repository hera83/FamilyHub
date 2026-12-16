using System.Globalization;
using web.Data.Models;
using web.Components.Ui;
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

    /// <summary>"3 af 12 punkter mangler", "Alt er klaret · 12 punkter", "5 ønsker" or "Ingen punkter endnu".</summary>
    public static string TallyText(ListTally tally)
    {
        // Wishes are never done, so they are counted on their own: a wish list is not "Alt er klaret".
        var items = tally.Items - tally.Wishes;
        var wishes = tally.Wishes > 0 ? Count(tally.Wishes, "ønske", "ønsker") : null;
        return tally switch
        {
            { Items: 0 } => "Ingen punkter endnu",
            _ when items == 0 => wishes!,
            { Missing: 0 } => Join($"Alt er klaret · {Count(items, "punkt", "punkter")}", wishes),
            _ => Join($"{tally.Missing} af {Count(items, "punkt", "punkter")} mangler", wishes),
        };
    }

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

    /// <summary>
    /// The section's items to show: as they were added, with ticked-off items and wrapped gifts sinking to the bottom.
    /// Guests and wishes stay in the order they were written.
    /// </summary>
    public static IReadOnlyList<ListItemDto> Ordered(ListSectionDto section) =>
        [.. section.Items.OrderBy(i => SinksToBottom(section.Kind, i.Status))];

    /// <summary>Ticked off: crossed out on the screen and sunk to the bottom. Only checklist items.</summary>
    public static bool IsDone(ListSectionKind kind, ListItemStatus status) =>
        kind == ListSectionKind.Checklist && kind.StatusFor(status) == ListItemStatus.Done;

    /// <summary>Ticked off, or a gift that is wrapped: nothing more to do, so it goes to the bottom.</summary>
    public static bool SinksToBottom(ListSectionKind kind, ListItemStatus status) =>
        IsDone(kind, status) || (kind == ListSectionKind.Gifts && kind.StatusFor(status) == ListItemStatus.Wrapped);

    /// <summary>The icon in the item's ring: open or ticked off, no answer, coming or not, idea, bought or wrapped, and a star for a wish.</summary>
    public static IconName StatusIcon(ListSectionKind kind, ListItemStatus status) => kind == ListSectionKind.Wishes
        ? IconName.Star
        : kind.StatusFor(status) switch
        {
            ListItemStatus.Done or ListItemStatus.Coming => IconName.CheckCircle,
            ListItemStatus.NotComing => IconName.XCircle,
            ListItemStatus.Idea => IconName.Sparkles,
            ListItemStatus.Bought => IconName.ShoppingCart,
            ListItemStatus.Wrapped => IconName.Gift,
            _ => IconName.Circle,
        };

    /// <summary>The colour of the status badge on guests and gifts: green when it is settled, blue when a gift is bought.</summary>
    public static HubTone StatusTone(ListItemStatus status) => status switch
    {
        ListItemStatus.Coming or ListItemStatus.Wrapped => HubTone.Success,
        ListItemStatus.Bought => HubTone.Info,
        _ => HubTone.Neutral,
    };

    /// <summary>
    /// The line under a section's name: "3 af 12 mangler" or "12 punkter", "14 kommer · 3 mangler svar · 2 kommer ikke" (people,
    /// so a family of four counts four), "2 idéer · 1 købt · 4 pakket ind" or "5 ønsker". Empty without items.
    /// </summary>
    public static string SectionSummary(ListSectionDto section)
    {
        var kind = section.Kind;
        var items = section.Items;
        if (items.Count == 0)
        {
            return "";
        }

        int People(ListItemStatus status) => items.Where(i => kind.StatusFor(i.Status) == status).Sum(i => Math.Max(1, i.Count));
        int Items(ListItemStatus status) => items.Count(i => kind.StatusFor(i.Status) == status);
        string? Part(int count, string text) => count > 0 ? $"{count} {text}" : null;

        return kind switch
        {
            ListSectionKind.Guests => Join(
                Part(People(ListItemStatus.Coming), "kommer"),
                Part(People(ListItemStatus.Pending), "mangler svar"),
                Part(People(ListItemStatus.NotComing), "kommer ikke")),
            ListSectionKind.Gifts => Join(
                Items(ListItemStatus.Idea) is var ideas and > 0 ? Count(ideas, "idé", "idéer") : null,
                Part(Items(ListItemStatus.Bought), "købt"),
                Part(Items(ListItemStatus.Wrapped), "pakket ind")),
            ListSectionKind.Wishes => Count(items.Count, "ønske", "ønsker"),
            _ => items.Count(i => kind.IsMissing(i.Status)) is var missing and > 0
                ? $"{missing} af {items.Count} mangler"
                : Count(items.Count, "punkt", "punkter"),
        };
    }

    /// <summary>The field at the bottom of a section: "Tilføj punkt", "Tilføj gæst", "Tilføj gave", "Tilføj ønske".</summary>
    public static string AddLabel(ListSectionKind kind) => $"Tilføj {ItemWord(kind)}";

    /// <summary>What one item of the kind is called: "punkt", "gæst", "gave", "ønske".</summary>
    public static string ItemWord(ListSectionKind kind) => kind switch
    {
        ListSectionKind.Guests => "gæst",
        ListSectionKind.Gifts => "gave",
        ListSectionKind.Wishes => "ønske",
        _ => "punkt",
    };

    /// <summary>The same in the definite form: "punktet", "gæsten", "gaven", "ønsket".</summary>
    public static string TheItemWord(ListSectionKind kind) => kind switch
    {
        ListSectionKind.Guests => "gæsten",
        ListSectionKind.Gifts => "gaven",
        ListSectionKind.Wishes => "ønsket",
        _ => "punktet",
    };

    /// <summary>An item's amount on its row: "299 kr.", for a wish "ca. 299 kr.".</summary>
    public static string AmountText(ListSectionKind kind, decimal amount) =>
        kind == ListSectionKind.Wishes ? $"ca. {DanishFormatHelper.Kroner(amount)}" : DanishFormatHelper.Kroner(amount);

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
            .GroupBy(i => PersonName(i, members), names)
            .Select(g => new RecipientSum(g.Key, g.Sum(i => i.Amount!.Value)))
            .ToList();
        return sums.Count < 2
            ? []
            : [.. sums.OrderBy(s => s.Name.Length == 0).ThenBy(s => s.Name, names).Select(s => s.Name.Length == 0 ? s with { Name = "Uden modtager" } : s)];
    }

    /// <summary>
    /// "Fra ønskeliste": the wish as a gift idea with its text, note and price. The recipient is the wish's own person, or else the
    /// family member the wish list is named after ("Emmas ønskeliste" → Emma).
    /// </summary>
    public static ListItemDraft GiftFromWish(ListItemDto wish, string listName, IReadOnlyList<FamilyMemberDto> members)
    {
        var member = Member(wish, members) ?? (wish.Person.Length == 0 ? MemberNamedIn(listName, members) : null);
        return new ListItemDraft(wish.Text, wish.Note, Person: member is null ? wish.Person : null, MemberId: member?.Id, Amount: wish.Amount);
    }

    /// <summary>The one household member whose first name is a word in <paramref name="text"/>, also as "Emmas". Null for none or several.</summary>
    public static FamilyMemberDto? MemberNamedIn(string text, IReadOnlyList<FamilyMemberDto> members)
    {
        var words = text.Split([' ', '-', '\'', '’', ',', '.', '(', ')', ':'], StringSplitOptions.RemoveEmptyEntries);
        var found = members
            .Where(m => m.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() is { } first &&
                        words.Any(w => Same(w, first) || Same(w, first + "s")))
            .ToList();
        return found.Count == 1 ? found[0] : null;
    }

    /// <summary>The gift is in the section already: the same text for the same recipient.</summary>
    public static bool IsInSection(ListItemDraft gift, ListSectionDto section) =>
        section.Items.Any(i =>
            Same(FamilyListRules.CleanText(i.Text) ?? "", FamilyListRules.CleanText(gift.Text) ?? "") &&
            i.MemberId == gift.MemberId &&
            (gift.MemberId is not null || Same(FamilyListRules.CleanPerson(i.Person), FamilyListRules.CleanPerson(gift.Person))));

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.InvariantCultureIgnoreCase);

    private static string Join(params string?[] parts) => string.Join(" · ", parts.Where(p => !string.IsNullOrEmpty(p)));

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
