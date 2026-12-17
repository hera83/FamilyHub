using web.Managers.Recipes.Rules;
using web.Managers.ShoppingLists.Dtos;
using web.Repositories.MambenoIngredientSnapshots.Dtos;

namespace web.Managers.ShoppingLists.Rules;

/// <summary>
/// Which ingredients are staples (salt, oil, flour): Mambeno's ingredient list decides – each ingredient there is registered as a
/// staple or not. The recipe book does not have Mambeno's ids, so an ingredient is looked up by its name. Names Mambeno does not
/// know use the catalogue (<see cref="Grocery.IsStaple"/>), and so does everything until the list has been fetched.
/// Pure functions – unit-tested.
/// </summary>
public static class StapleRules
{
    // Mambeno writes a note after the name ("grillost - også kaldet halloumi"), recipes after a comma or in brackets.
    private static readonly string[] NoteStarts = [" - ", " – ", ",", " ("];

    /// <summary>
    /// Mambeno's ingredients by name (true = staple): the whole name and the name without its note. A whole name wins over a name
    /// without a note, and a name without a note that Mambeno registers both ways is left out (then the catalogue decides).
    /// </summary>
    public static IReadOnlyDictionary<string, bool> Index(IEnumerable<MambenoIngredientDto> ingredients)
    {
        ArgumentNullException.ThrowIfNull(ingredients);
        var list = ingredients.OrderBy(i => i.Id).ToList();
        var index = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var ingredient in list)
        {
            var name = RecipeMath.NormalizeName(ingredient.Name);
            if (name.Length > 0)
            {
                index.TryAdd(name, ingredient.IsStaple);
            }
        }

        var plain = new Dictionary<string, bool?>(StringComparer.Ordinal);
        foreach (var ingredient in list)
        {
            var name = WithoutNote(ingredient.Name);
            if (name.Length == 0 || index.ContainsKey(name))
            {
                continue;
            }

            plain[name] = plain.TryGetValue(name, out var seen) && seen != ingredient.IsStaple ? null : ingredient.IsStaple;
        }

        foreach (var (name, staple) in plain)
        {
            if (staple is { } value)
            {
                index[name] = value;
            }
        }

        return index;
    }

    /// <summary>
    /// Whether an ingredient is a staple. Mambeno is asked first – the name as it is, without its note, cleaned like the catalogue
    /// cleans it ("salt efter smag" → "salt"), and the catalogue's names for the grocery (<paramref name="identity"/>). Unknown there,
    /// or no list fetched (<paramref name="index"/> null or empty) = the catalogue's own answer.
    /// </summary>
    public static bool IsStaple(string? name, GroceryIdentity identity, IReadOnlyDictionary<string, bool>? index)
    {
        ArgumentNullException.ThrowIfNull(identity);
        if (index is { Count: > 0 })
        {
            foreach (var candidate in Candidates(name, identity))
            {
                if (index.TryGetValue(candidate, out var staple))
                {
                    return staple;
                }
            }
        }

        return identity.Grocery?.IsStaple ?? false;
    }

    /// <summary>"grillost - også kaldet halloumi" → "grillost", "kærnemælk, a38 eller ymer" → "kærnemælk". Lower case.</summary>
    public static string WithoutNote(string? name)
    {
        var text = RecipeMath.NormalizeName(name);
        foreach (var start in NoteStarts)
        {
            var at = text.IndexOf(start, StringComparison.Ordinal);
            if (at > 0)
            {
                text = text[..at];
            }
        }

        return text.Trim();
    }

    private static IEnumerable<string> Candidates(string? name, GroceryIdentity identity)
    {
        yield return RecipeMath.NormalizeName(name);
        yield return WithoutNote(name);
        yield return GroceryCatalog.Clean(name);
        if (identity.Grocery is { } grocery)
        {
            foreach (var alias in grocery.Aliases.Prepend(grocery.Name))
            {
                yield return GroceryCatalog.Clean(alias);
            }
        }
    }
}
