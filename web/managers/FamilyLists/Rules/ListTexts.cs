using web.Data.Models;
using web.Extensions;
using web.Repositories.FamilyLists.Dtos;
using web.Repositories.Households.Dtos;

namespace web.Managers.FamilyLists.Rules;

/// <summary>
/// The lists' Danish words that the screen and the printed list share: a section's summary, amounts and whom an item is for.
/// Pure functions, unit-tested.
/// </summary>
public static class ListTexts
{
    /// <summary>"1 punkt", "3 punkter".</summary>
    public static string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

    /// <summary>The non-empty parts with " · " between them.</summary>
    public static string Join(params string?[] parts) => string.Join(" · ", parts.Where(p => !string.IsNullOrEmpty(p)));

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

    /// <summary>An item's amount: "299 kr.", for a wish "ca. 299 kr.".</summary>
    public static string AmountText(ListSectionKind kind, decimal amount) =>
        kind == ListSectionKind.Wishes ? $"ca. {DanishFormatHelper.Kroner(amount)}" : DanishFormatHelper.Kroner(amount);

    /// <summary>The member the item is for – null when it is for nobody, a name typed by hand, or a member who has left.</summary>
    public static FamilyMemberDto? Member(ListItemDto item, IReadOnlyList<FamilyMemberDto> members) =>
        item.MemberId is { } id ? members.FirstOrDefault(m => m.Id == id) : null;

    /// <summary>The name the item is for: the member's name, or the name typed by hand ("Mormor"). Empty for nobody.</summary>
    public static string PersonName(ListItemDto item, IReadOnlyList<FamilyMemberDto> members) =>
        Member(item, members)?.Name ?? item.Person;
}
