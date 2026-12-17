using web.Data.Models;
using web.Extensions;
using web.Managers.Recipes.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.Recipes.Rules;

/// <summary>
/// "Inspiration": recipes from Mambeno. A chosen one is kept with the dish on the meal plan – never copied into the family's
/// recipe book, which would fill it with duplicates. Pure functions – unit-tested.
/// </summary>
public static class Inspiration
{
    /// <summary>Written as the recipe's author, so the family can see where it came from.</summary>
    public const string Author = "Mambeno";

    /// <summary>
    /// The recipe book's recipe with a Mambeno recipe's title (case and spacing ignored) – the family's own or a copy from before the
    /// meal plan kept Mambeno's recipes itself. Null = the book does not have it.
    /// </summary>
    public static RecipeDto? FindInBook(MambenoRecipe recipe, IEnumerable<RecipeDto> book)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var title = TitleKey(recipe.Title);
        return book.FirstOrDefault(r => TitleKey(r.Title) == title);
    }

    /// <summary>The Mambeno category a course starts on: main course → "Aftensmad", dessert → "Kager, bagværk og sødt", starter → all.</summary>
    public static int? CategoryFor(DinnerCourse course, IEnumerable<MambenoCategory> categories)
    {
        var word = course switch
        {
            DinnerCourse.Main => "aftensmad",
            DinnerCourse.Dessert => "sødt",
            _ => null,
        };

        return word is null
            ? null
            : categories.FirstOrDefault(c => c.IsTopLevel && c.RecipeCount > 0 && c.Name.Contains(word, StringComparison.OrdinalIgnoreCase))?.Id;
    }

    /// <summary>
    /// The recipe as the app's own, for the meal plan to keep with the dish – it is never copied into the recipe book.
    /// <c>MambenoId</c> (and <c>Id</c>) are Mambeno's id, the category is Mambeno's main category, and the amounts are the ones
    /// Mambeno gave (for the family's number of people when it was asked for them). Groups ("Dressing") become sub-headings
    /// ("Dressing:"), the way the recipe book writes them, so the dialog, the shopping list and the printout read it like the book's.
    /// </summary>
    public static RecipeDto ToRecipe(MambenoRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return new RecipeDto
        {
            Id = recipe.Id,
            MambenoId = recipe.Id,
            Title = Cut(recipe.Title, RecipeDraft.MaxTitleLength),
            Category = recipe.Category.Trim(),
            PrepTimeMinutes = Math.Max(0, recipe.PrepTimeMinutes),
            CookTimeMinutes = Math.Max(0, recipe.CookTimeMinutes),
            TotalTimeMinutes = Math.Max(0, recipe.TotalTimeMinutes),
            Servings = Math.Max(0, recipe.Servings),
            Author = Author,
            Notes = Notes(recipe),
            LastModified = recipe.LastModified,
            ImageUrl = recipe.ImageUrl,
            Ingredients = Ingredients(recipe.Ingredients),
            Steps = [.. recipe.Steps.Where(step => !string.IsNullOrWhiteSpace(step)).Select(step => step.Trim())],
        };
    }

    /// <summary>"35 min · 4 personer · Fisk" – the facts that exist, for the list.</summary>
    public static string Summary(MambenoRecipe recipe) =>
        string.Join(" · ", new[] { Time(recipe), Servings(recipe), recipe.Category.Length > 0 ? recipe.Category : null }.OfType<string>());

    /// <summary>"45 min" – null when Mambeno has no time.</summary>
    public static string? Time(MambenoRecipe recipe) =>
        recipe.HasTime ? DanishFormatHelper.Duration(TimeSpan.FromMinutes(recipe.TotalTimeMinutes)) : null;

    /// <summary>"4 personer" – null when unknown.</summary>
    public static string? Servings(MambenoRecipe recipe) => recipe.Servings switch
    {
        <= 0 => null,
        1 => "1 person",
        var n => $"{n} personer",
    };

    /// <summary>"½ spsk paprika" – the amount the Danish way.</summary>
    public static string LineText(MambenoIngredient ingredient)
    {
        var amount = ingredient.Quantity is { } quantity and > 0 ? RecipeMath.FormatQuantity(quantity) : ingredient.Amount;
        return string.Join(' ', new[] { amount, ingredient.Unit, ingredient.Name }.Where(p => p.Length > 0));
    }

    private static IReadOnlyList<RecipeIngredientDto> Ingredients(IReadOnlyList<MambenoIngredient> ingredients)
    {
        var lines = new List<RecipeIngredientDto>();
        var grouped = ingredients.Any(i => i.Group is not null);
        string? group = null;
        foreach (var ingredient in ingredients)
        {
            if (ingredient.Name.Trim().Length == 0)
            {
                continue;
            }

            if (grouped && ingredient.Group is { } name && name != group && name.Trim().TrimEnd(':').Trim() is { Length: > 0 } heading)
            {
                lines.Add(new RecipeIngredientDto { Name = heading + ":" });
            }

            group = ingredient.Group;
            var quantity = ingredient.Quantity is { } number and > 0 ? number : (double?)null;
            lines.Add(new RecipeIngredientDto
            {
                // "0.5" from Mambeno is written "½" here, the way the dialog and the printout write the book's amounts.
                Amount = quantity is { } q ? RecipeMath.FormatQuantity(q) : ingredient.Amount.Trim().Replace('.', ','),
                Quantity = quantity,
                Unit = ingredient.Unit.Trim(),
                Name = ingredient.Name.Trim(),
            });
        }

        return lines;
    }

    private static string Notes(MambenoRecipe recipe)
    {
        var parts = new List<string>();
        if (recipe.Description.Length > 0)
        {
            parts.Add(recipe.Description);
        }

        if (recipe.Notes.Length > 0)
        {
            parts.Add(recipe.Notes);
        }

        parts.Add(recipe.SourceUrl is { } url ? $"Fra Mambeno: {url}" : "Fra Mambeno.");
        return string.Join("\n\n", parts);
    }

    private static string TitleKey(string title) =>
        string.Join(' ', title.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLower(DanishFormatHelper.Culture);

    private static string Cut(string text, int max)
    {
        var trimmed = text.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max].TrimEnd();
    }
}
