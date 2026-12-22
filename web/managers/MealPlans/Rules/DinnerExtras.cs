using web.Data.Models;
using web.Extensions;
using web.Managers.ShoppingLists.Rules;
using web.Repositories.Dinners.Dtos;

namespace web.Managers.MealPlans.Rules;

/// <summary>
/// "Ekstra" (<see cref="DinnerCourse.Extra"/>): a little extra on the day's menu, typically vegetables for the children to nibble on.
/// It is groceries, not a recipe – they go on the shopping list without amounts. Pure functions – unit-tested.
/// </summary>
public static class DinnerExtras
{
    /// <summary>The most groceries in one extra.</summary>
    public const int MaxItems = 20;

    /// <summary>The longest grocery name – the same as a fixed item on the shopping list.</summary>
    public const int MaxItemLength = FixedItemRules.MaxNameLength;

    /// <summary>How far back the family's own groceries are offered again (<see cref="OwnItems"/>).</summary>
    public const int MonthsBack = DinnerHistory.MonthsBack;

    /// <summary>Vegetables to nibble on, as the grocery catalogue names them – the choices the picker starts with.</summary>
    public static IReadOnlyList<string> Suggestions { get; } =
    [
        "Agurk", "Snackagurker", "Cherrytomater", "Snackpeber", "Peberfrugt", "Gulerødder",
        "Sukkerærter", "Radiser", "Broccoli", "Blomkål", "Bladselleri",
    ];

    extension(DinnerDto dish)
    {
        /// <summary>The day's extra – groceries, not a recipe.</summary>
        public bool IsExtra => dish.Course == DinnerCourse.Extra;

        /// <summary>The extra's groceries; empty for every other course (and for an extra whose groceries could not be read).</summary>
        public IReadOnlyList<string> ExtraItems => dish.IsExtra ? dish.Items ?? [] : [];
    }

    /// <summary>
    /// The groceries as they are saved: trimmed, single spaces, capital first letter, at most <see cref="MaxItemLength"/> characters,
    /// each grocery once (by the key the shopping list adds up by, so "Agurk" and "agurker" are one) in the order given, at most
    /// <see cref="MaxItems"/>. Empty when nothing is left.
    /// </summary>
    public static IReadOnlyList<string> Clean(IEnumerable<string?>? items)
    {
        List<string> cleaned = [];
        HashSet<string> keys = new(StringComparer.Ordinal);
        foreach (var item in items ?? [])
        {
            if (FixedItemRules.CleanName(item) is not { } name || !keys.Add(Key(name)))
            {
                continue;
            }

            cleaned.Add(name);
            if (cleaned.Count == MaxItems)
            {
                break;
            }
        }

        return cleaned;
    }

    /// <summary>The same grocery as the shopping list sees it: "Agurk" and "agurker" give the same key.</summary>
    public static string Key(string? item)
    {
        var key = GroceryCatalog.Identify(item).Key;
        return key.Length > 0 ? key : (item ?? "").Trim().ToLower(DanishFormatHelper.Culture);
    }

    /// <summary>One of <see cref="Suggestions"/> (or the same grocery written another way).</summary>
    public static bool IsSuggestion(string? item)
    {
        var key = Key(item);
        return Suggestions.Any(s => Key(s) == key);
    }

    /// <summary>
    /// The extra's title, so the week shows what is on: "Agurk", "Agurk og cherrytomater", "Agurk, snackpeber og cherrytomater". At most
    /// <see cref="Dinner.MaxTitleLength"/> characters – a long list ends with "og 5 mere". Empty without groceries.
    /// </summary>
    public static string Title(IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            return "";
        }

        var names = items.Select((item, i) => i == 0 ? DanishFormatHelper.Capitalize(item) : LowerFirst(item)).ToList();
        var full = Join(names);
        if (full.Length <= Dinner.MaxTitleLength)
        {
            return full;
        }

        for (var shown = names.Count - 1; shown >= 1; shown--)
        {
            var text = $"{string.Join(", ", names.Take(shown))} og {names.Count - shown} mere";
            if (text.Length <= Dinner.MaxTitleLength)
            {
                return text;
            }
        }

        return MealPlanRules.Limit(full, Dinner.MaxTitleLength);
    }

    /// <summary>
    /// "ekstra tirsdag og torsdag": the days with an extra, for the shopping list's heading on the screen and on paper. Each day
    /// once, in order. Empty without extras.
    /// </summary>
    public static string DaysText(IEnumerable<DinnerDto> extras)
    {
        ArgumentNullException.ThrowIfNull(extras);
        var days = extras
            .Where(d => d.IsExtra)
            .Select(d => d.Date)
            .Distinct()
            .Order()
            .Select(date => date.ToString("dddd", DanishFormatHelper.Culture))
            .ToList();
        return days.Count == 0 ? "" : $"ekstra {Join(days)}";
    }

    /// <summary>
    /// The groceries the family has written in an extra themselves (not one of <see cref="Suggestions"/>), so the picker offers them
    /// again: each once, the latest used first, at most <see cref="MaxItems"/>.
    /// </summary>
    public static IReadOnlyList<string> OwnItems(IEnumerable<DinnerDto> dishes)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        var items = dishes
            .Where(d => d.IsExtra)
            .OrderByDescending(d => d.Date)
            .SelectMany(d => d.ExtraItems)
            .Where(item => !IsSuggestion(item));
        return Clean(items);
    }

    private static string Join(IReadOnlyList<string> names) =>
        names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} og {names[^1]}";

    // "Cherrytomater" → "cherrytomater", but "MMS" and "iPad" stay as they are.
    private static string LowerFirst(string item) =>
        item.Length > 1 && char.IsUpper(item[0]) && char.IsLower(item[1])
            ? char.ToLower(item[0], DanishFormatHelper.Culture) + item[1..]
            : item;
}
