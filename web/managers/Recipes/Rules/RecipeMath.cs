using System.Globalization;
using System.Text.RegularExpressions;
using web.Extensions;
using web.Managers.Recipes.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.Recipes.Rules;

/// <summary>
/// Portions, amounts and shopping lists. Pure functions – no API calls, unit-tested.
/// Amounts are shown the Danish way: halves and quarters as ½ ¼ ¾, otherwise a decimal comma.
/// </summary>
public static partial class RecipeMath
{
    private static readonly Dictionary<string, string> UnitSynonyms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["g"] = "gram",
        ["gr"] = "gram",
        ["gr."] = "gram",
        ["spiseskefuld"] = "spsk",
        ["spiseskefulde"] = "spsk",
        ["teskefuld"] = "tsk",
        ["teskefulde"] = "tsk",
        ["stk."] = "stk",
        ["styk"] = "stk",
    };

    /// <summary>The factor from the recipe's own number of people to <paramref name="servings"/>. 1 when the recipe has no number.</summary>
    public static double Factor(RecipeDto recipe, int servings)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return recipe.CanScale && servings > 0 ? (double)servings / recipe.Servings : 1;
    }

    /// <summary>The ingredient list for <paramref name="servings"/> people (the recipe's own number when it has none).</summary>
    public static IReadOnlyList<ScaledIngredient> Scale(RecipeDto recipe, int servings) =>
        Scale(recipe.Ingredients, Factor(recipe, servings));

    /// <summary>
    /// A copy of the recipe for <paramref name="servings"/> people: every number is worked out again ("2 dl" → "2½ dl"),
    /// also both ends of a range ("2-3" → "4-6"), and <see cref="RecipeDto.Servings"/> is the new number.
    /// Text amounts ("en knivspids") are kept. The recipe itself when it has no number of people, or already is for that many.
    /// </summary>
    public static RecipeDto ForServings(RecipeDto recipe, int servings)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        if (!recipe.CanScale || servings <= 0 || servings == recipe.Servings)
        {
            return recipe;
        }

        var factor = Factor(recipe, servings);
        return recipe with
        {
            Servings = servings,
            Ingredients = [.. recipe.Ingredients.Select(i => ScaleLine(i, factor))],
        };
    }

    private static RecipeIngredientDto ScaleLine(RecipeIngredientDto ingredient, double factor)
    {
        if (ingredient.IsHeading)
        {
            return ingredient;
        }

        if (ingredient.Quantity is { } quantity)
        {
            return ingredient with { Quantity = quantity * factor, Amount = FormatQuantity(quantity * factor) };
        }

        var range = RangePattern().Match(ingredient.Amount);
        return range.Success
            && TryReadNumber(range.Groups[1].Value, out var low)
            && TryReadNumber(range.Groups[2].Value, out var high)
            ? ingredient with { Amount = $"{FormatQuantity(low * factor)}-{FormatQuantity(high * factor)}" }
            : ingredient;
    }

    private static bool TryReadNumber(string text, out double value) =>
        double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value > 0;

    [GeneratedRegex(@"^\s*(\d+(?:[.,]\d+)?)\s*[-–]\s*(\d+(?:[.,]\d+)?)\s*$")]
    private static partial Regex RangePattern();

    public static IReadOnlyList<ScaledIngredient> Scale(IEnumerable<RecipeIngredientDto> ingredients, double factor) =>
    [
        .. ingredients.Select(i => i.IsHeading
            ? new ScaledIngredient { Name = i.Name, IsHeading = true }
            : i.Quantity is { } quantity
                ? new ScaledIngredient { Name = i.Name, Unit = i.Unit, Quantity = quantity * factor, AmountText = FormatQuantity(quantity * factor) }
                : new ScaledIngredient { Name = i.Name, Unit = i.Unit, AmountText = i.Amount }),
    ];

    /// <summary>
    /// A quantity the way a Danish recipe writes it: 1.5 → "1½", 0.25 → "¼", 0.3333 → "⅓", 2.4 → "2,4", 1250 → "1250".
    /// Rounded sensibly: whole numbers from 10 up, one decimal below (two below 0,1).
    /// </summary>
    public static string FormatQuantity(double quantity)
    {
        if (double.IsNaN(quantity) || double.IsInfinity(quantity) || quantity <= 0)
        {
            return "0";
        }

        if (quantity >= 10)
        {
            return Math.Round(quantity, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        }

        var whole = Math.Floor(quantity);
        var fraction = quantity - whole;
        foreach (var (value, glyph) in Fractions)
        {
            if (Math.Abs(fraction - value) < 0.02)
            {
                return whole == 0 ? glyph : whole.ToString("0", CultureInfo.InvariantCulture) + glyph;
            }
        }

        if (fraction < 0.02 || fraction > 0.98)
        {
            return Math.Round(quantity).ToString("0", CultureInfo.InvariantCulture);
        }

        var decimals = quantity < 0.1 ? 2 : 1;
        return Math.Round(quantity, decimals, MidpointRounding.AwayFromZero).ToString(decimals == 2 ? "0.##" : "0.#", DanishFormatHelper.Culture);
    }

    private static readonly (double Value, string Glyph)[] Fractions =
    [
        (0.25, "¼"),
        (1.0 / 3, "⅓"),
        (0.5, "½"),
        (2.0 / 3, "⅔"),
        (0.75, "¾"),
    ];

    /// <summary>"spiseskefuld" → "spsk", "g" → "gram" … so the same unit is added up on a shopping list.</summary>
    public static string NormalizeUnit(string? unit)
    {
        var text = (unit ?? "").Trim();
        return UnitSynonyms.TryGetValue(text, out var normalized) ? normalized : text.ToLower(DanishFormatHelper.Culture);
    }

    /// <summary>The key used to recognise the same ingredient in different recipes: "Kærnemælk." ≈ "kærnemælk".</summary>
    public static string NormalizeName(string? name) =>
        string.Join(' ', (name ?? "").Trim().TrimEnd('.', ',', ':').ToLower(DanishFormatHelper.Culture)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// One combined shopping list for several dishes: the same ingredient in the same unit is added up
    /// ("2 dl mælk" + "1½ dl mælk" = "3½ dl mælk"). Sub-headings ("Glasur:") are left out.
    /// Sorted A–Å.
    /// </summary>
    /// <param name="dishes">Each recipe with the number of people it is made for (0 = the recipe's own number).</param>
    public static IReadOnlyList<ShoppingItem> CombineForShopping(IEnumerable<(RecipeDto Recipe, int Servings)> dishes)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        var groups = new Dictionary<(string Name, string Unit), Accumulator>();
        var order = new List<(string Name, string Unit)>();
        foreach (var (recipe, servings) in dishes)
        {
            var factor = Factor(recipe, servings);
            foreach (var ingredient in recipe.Ingredients.Where(i => !i.IsHeading))
            {
                var key = (NormalizeName(ingredient.Name), NormalizeUnit(ingredient.Unit));
                if (key.Item1.Length == 0)
                {
                    continue;
                }

                if (!groups.TryGetValue(key, out var group))
                {
                    group = new Accumulator(ingredient.Name.Trim().TrimEnd('.', ','), key.Item2);
                    groups[key] = group;
                    order.Add(key);
                }

                group.Add(recipe.Id, ingredient, factor);
            }
        }

        var comparer = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);
        return [.. order.Select(k => groups[k].ToItem()).OrderBy(i => i.Name, comparer).ThenBy(i => i.Unit, comparer)];
    }

    private sealed class Accumulator(string name, string unit)
    {
        private readonly List<int> recipeIds = [];
        private readonly List<string> texts = [];
        private double sum;
        private bool allNumbers = true;
        private bool any;

        public void Add(int recipeId, RecipeIngredientDto ingredient, double factor)
        {
            if (!recipeIds.Contains(recipeId))
            {
                recipeIds.Add(recipeId);
            }

            if (ingredient.Quantity is { } quantity)
            {
                sum += quantity * factor;
                texts.Add(FormatQuantity(quantity * factor));
                any = true;
            }
            else if (ingredient.Amount.Length > 0)
            {
                allNumbers = false;
                texts.Add(ingredient.Amount);
                any = true;
            }
        }

        public ShoppingItem ToItem() => new()
        {
            Name = name,
            Unit = unit,
            Quantity = any && allNumbers ? sum : null,
            AmountText = !any ? "" : allNumbers ? FormatQuantity(sum) : string.Join(" + ", texts),
            RecipeIds = recipeIds,
        };
    }
}
