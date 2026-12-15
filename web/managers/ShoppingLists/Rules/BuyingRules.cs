using web.Data.Models;
using web.Repositories.GroceryRules.Dtos;

namespace web.Managers.ShoppingLists.Rules;

/// <summary>How the family's own way of buying a grocery is used and saved – pure functions, unit-tested.</summary>
public static class BuyingRules
{
    /// <summary>At most this many pack sizes per grocery.</summary>
    public const int MaxPackSizes = 3;

    extension(GroceryRuleDto rule)
    {
        /// <summary>Packs are used: <see cref="BuyMode.Packs"/> with a measure and at least one size.</summary>
        public bool UsesPacks => rule.Mode == BuyMode.Packs && rule.PackMeasure is not null && rule.PackSizes.Count > 0;
    }

    /// <summary>
    /// The rule as it is saved: a key (<see cref="ArgumentException"/> without one), at most <see cref="MaxPackSizes"/> positive
    /// sizes, largest first, and packs only with sizes and a measure.
    /// </summary>
    public static GroceryRuleDto Normalized(this GroceryRuleDto rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (string.IsNullOrWhiteSpace(rule.Key) || rule.Key.Length > GroceryRule.MaxKeyLength)
        {
            throw new ArgumentException("Varen mangler.", nameof(rule));
        }

        var sizes = rule.PackSizes.Where(s => s > 0 && double.IsFinite(s)).Distinct().OrderDescending().Take(MaxPackSizes).ToList();
        return rule with
        {
            Mode = sizes.Count > 0 && rule.PackMeasure is not null ? rule.Mode : BuyMode.Total,
            PackMeasure = sizes.Count > 0 ? rule.PackMeasure : null,
            PackSizes = sizes,
        };
    }
}
