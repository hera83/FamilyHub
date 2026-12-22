using System.Globalization;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlans.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>The dishes AI suggests as text ("bog:12", "mambeno:345", "egen:1") and back – pure functions, unit-tested.</summary>
public static class AiDishKeys
{
    public const string BookPrefix = "bog";

    public const string MambenoPrefix = "mambeno";

    public const string OwnPrefix = "egen";

    extension(AiDishKey key)
    {
        /// <summary>"bog:12", "mambeno:345", "egen:1": how the model sees and writes the dish.</summary>
        public string Text => $"{Prefix(key.Source)}:{key.Id.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Reads a dish the model wrote: "bog:12", "mambeno:345" or "egen:1", also with other case, spaces or a dash ("Bog - 12"). False for
    /// anything else, so the agent can say that the id is unknown.
    /// </summary>
    public static bool TryParse(string? text, out AiDishKey key)
    {
        key = default;
        var trimmed = text?.Trim() ?? string.Empty;
        var digits = trimmed.IndexOfAny("0123456789".ToCharArray());
        if (digits <= 0)
        {
            return false;
        }

        // One separator at most: "bog:12", "bog-12", "bog 12" – not "bog:-12".
        var prefix = trimmed[..digits].Trim();
        prefix = (prefix.EndsWith(':') || prefix.EndsWith('-') ? prefix[..^1] : prefix).Trim().ToLowerInvariant();
        AiDishSource? source = prefix switch
        {
            BookPrefix => AiDishSource.Book,
            MambenoPrefix => AiDishSource.Mambeno,
            OwnPrefix => AiDishSource.Own,
            _ => null,
        };

        if (source is null || !int.TryParse(trimmed[digits..], NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
        {
            return false;
        }

        key = new AiDishKey(source.Value, id);
        return true;
    }

    /// <summary>A recipe as AI knows it: Mambeno's id for a recipe from Mambeno (<c>MambenoId</c>), else the book's.</summary>
    public static AiDishKey Of(RecipeDto recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return recipe.MambenoId is { } mambenoId ? new AiDishKey(AiDishSource.Mambeno, mambenoId) : new AiDishKey(AiDishSource.Book, recipe.Id);
    }

    /// <summary>
    /// A dish from the meal plan as AI knows it. Null for the family's own dish ("Pizza ude"): it has no id, so <c>AiReuse.Plan</c> numbers
    /// the own dishes it offers, and they are known by their title.
    /// </summary>
    public static AiDishKey? Of(EatenDish dish)
    {
        ArgumentNullException.ThrowIfNull(dish);
        return dish.RecipeId is { } id ? new AiDishKey(AiDishSource.Book, id)
            : dish.MambenoRecipe?.MambenoId is { } mambenoId ? new AiDishKey(AiDishSource.Mambeno, mambenoId)
            : null;
    }

    private static string Prefix(AiDishSource source) => source switch
    {
        AiDishSource.Mambeno => MambenoPrefix,
        AiDishSource.Own => OwnPrefix,
        _ => BookPrefix,
    };
}
