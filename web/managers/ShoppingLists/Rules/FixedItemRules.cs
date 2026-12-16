using web.Data.Models;
using web.Extensions;
using web.Managers.MealPlans.Rules;
using web.Managers.Recipes.Rules;
using web.Managers.ShoppingLists.Dtos;
using web.Repositories.FixedItems.Dtos;

namespace web.Managers.ShoppingLists.Rules;

/// <summary>The fixed items' rules: limits, units, amounts and cleaning – pure functions, unit-tested.</summary>
public static class FixedItemRules
{
    public const int MaxNameLength = FixedItem.MaxNameLength;

    /// <summary>The largest amount the stepper offers.</summary>
    public const int MaxQuantity = 50;

    /// <summary>The units to choose between. Empty = no unit ("2 skyr").</summary>
    public static IReadOnlyList<string> Units { get; } = ["stk", "pakke", "pose", "bakke", "l", "kg"];

    extension(FixedItemDto item)
    {
        /// <summary>On the list every week (not only in one week).</summary>
        public bool IsEveryWeek => item.Week is null;

        /// <summary>"2 stk", "1½ l", "3 pakker" – empty without an amount.</summary>
        public string AmountText => FormatAmount(item.Quantity, item.Unit);
    }

    public static string FormatAmount(decimal quantity, string unit)
    {
        if (quantity <= 0)
        {
            return "";
        }

        var number = RecipeMath.FormatQuantity((double)quantity);
        var word = ShoppingUnits.Plural(unit, (double)quantity);
        return word.Length == 0 ? number : $"{number} {word}";
    }

    /// <summary>Half steps for litres and kilos, whole steps for the rest.</summary>
    public static decimal StepFor(string unit) => unit is "l" or "kg" ? 0.5m : 1m;

    /// <summary>Trimmed, single spaces, capital first letter, at most <see cref="MaxNameLength"/> characters. Null when nothing is left.</summary>
    public static string? CleanName(string? name)
    {
        var text = string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return text.Length == 0 ? null : DanishFormatHelper.Capitalize(MealPlanRules.Limit(text, MaxNameLength));
    }

    /// <summary>
    /// The grocery is on the week's list already – as a fixed item, a dish's ingredient or a staple marked as missing – found by the
    /// same key the list adds up by ("Sød mælk" and "mælk" are the same). Crossed-out groceries count: they are on the list.
    /// </summary>
    public static bool IsOnList(ShoppingList list, string? name)
    {
        ArgumentNullException.ThrowIfNull(list);
        var key = GroceryCatalog.Identify(name).Key;
        return key.Length > 0 && list.Lines.Any(l => l.IsOnList && l.Key == key);
    }

    /// <summary>
    /// The draft as it is saved: a clean name (<see cref="ArgumentException"/> without one), an amount between 0 and
    /// <see cref="MaxQuantity"/>, a known unit only with an amount, and the Monday of its week.
    /// </summary>
    public static FixedItemDraft Normalized(this FixedItemDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var name = CleanName(draft.Name) ?? throw new ArgumentException("Skriv en vare.", nameof(draft));
        var quantity = Math.Clamp(draft.Quantity, 0, MaxQuantity);
        var unit = quantity > 0 && Units.Contains(draft.Unit) ? draft.Unit : "";
        return new FixedItemDraft(name, quantity, unit, draft.Week is { } week ? MealPlanRules.WeekStart(week) : null);
    }
}
