using web.Extensions;
using web.Managers.MealPlans.Dtos;
using web.Managers.Recipes.Rules;
using web.Repositories.Dinners.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlans.Rules;

/// <summary>
/// "Fået før": the dishes the family has had on the meal plan in the last <see cref="MonthsBack"/> months, so "Vælg ret" can put
/// them at the top of a search with a star. The meal plan's own dishes are the history – nothing else is stored. Pure functions –
/// unit-tested.
/// </summary>
public static class DinnerHistory
{
    /// <summary>How far back the meal plan is read.</summary>
    public const int MonthsBack = 3;

    private static readonly StringComparer TitleOrder = StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true);

    /// <summary>The first day that counts: the same date <see cref="MonthsBack"/> months before <paramref name="today"/>.</summary>
    public static DateOnly Since(DateOnly today) => today.AddMonths(-MonthsBack);

    /// <summary>
    /// One <see cref="EatenDish"/> per dish on the meal plan from <see cref="Since"/> to yesterday – today's and coming dishes are
    /// planned, not eaten yet. A dish is known by the recipe book's id, Mambeno's id or – for the family's own dish – its title (case
    /// and spacing ignored). The title and Mambeno's recipe are the latest ones. Latest eaten first.
    /// </summary>
    public static IReadOnlyList<EatenDish> Eaten(IEnumerable<DinnerDto> dishes, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        var since = Since(today);
        return Group(dishes.Where(d => d.Date >= since && d.Date < today));
    }

    /// <summary>
    /// One <see cref="EatenDish"/> per dish among <paramref name="dishes"/>, whatever their dates – known as in <see cref="Eaten"/>
    /// (the book's id, Mambeno's id or the own dish's title). An extra (groceries, not a dish) is left out. AI's suggestions use it for
    /// their own periods. Latest first.
    /// </summary>
    public static IReadOnlyList<EatenDish> Group(IEnumerable<DinnerDto> dishes)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        return Order(dishes
            .Where(d => !d.IsExtra)
            .Where(d => d.RecipeId is not null || d.MambenoRecipe is not null || MealPlanRules.CleanTitle(d.Title) is not null)
            .GroupBy(Key)
            .Select(g =>
            {
                var latest = g.MaxBy(d => d.Date)!;
                return new EatenDish(
                    MealPlanRules.CleanTitle(latest.Title) ?? latest.Title,
                    latest.Date,
                    g.Select(d => d.Date).Distinct().Count(),
                    latest.RecipeId,
                    latest.RecipeId is null ? latest.MambenoRecipe : null);
            }));
    }

    /// <summary>
    /// The history as the recipe book is now: a dish from Mambeno, or the family's own dish, with the title of a recipe in the book is
    /// the book's (as when a recipe from Mambeno is chosen today), a recipe the book no longer has is left out, and a dish that is
    /// now the same as another one is counted once (latest date, all the days).
    /// </summary>
    public static IReadOnlyList<EatenDish> Resolve(IEnumerable<EatenDish> eaten, IEnumerable<RecipeDto> book)
    {
        ArgumentNullException.ThrowIfNull(eaten);
        ArgumentNullException.ThrowIfNull(book);
        var recipes = book.ToList();
        var byId = recipes.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First());
        var byTitle = recipes.GroupBy(r => Inspiration.TitleKey(r.Title)).ToDictionary(g => g.Key, g => g.First());

        var resolved = new List<EatenDish>();
        foreach (var dish in eaten)
        {
            if (dish.RecipeId is { } id)
            {
                if (byId.TryGetValue(id, out var recipe))
                {
                    resolved.Add(dish with { Title = recipe.Title });
                }
            }
            else if (byTitle.TryGetValue(Inspiration.TitleKey(dish.Title), out var inBook))
            {
                resolved.Add(dish with { Title = inBook.Title, RecipeId = inBook.Id, MambenoRecipe = null });
            }
            else
            {
                resolved.Add(dish);
            }
        }

        return Order(resolved
            .GroupBy(Key)
            .Select(g => g.Count() == 1
                ? g.First()
                : g.MaxBy(d => d.LastEaten)! with { Times = g.Sum(d => d.Times) }));
    }

    /// <summary>
    /// The dishes from the history that match a search, for the top of "Vælg ret" – latest eaten first. A recipe (the book's, looked up
    /// with <paramref name="findInBook"/>, or Mambeno's kept with the dish) matches like the recipe book's search (title, category, notes
    /// or an ingredient), the family's own dish by its title. One of the book's categories (<paramref name="categoryId"/>) shows only
    /// the book's recipes in it. Nothing without a search: the list is then the category's recipes, as before.
    /// </summary>
    public static IReadOnlyList<EatenDish> Matching(IEnumerable<EatenDish> eaten, string? search, int? categoryId, Func<int, RecipeDto?> findInBook)
    {
        ArgumentNullException.ThrowIfNull(eaten);
        ArgumentNullException.ThrowIfNull(findInBook);
        var text = search?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        return Order(eaten.Where(dish => dish switch
        {
            { RecipeId: { } id } => findInBook(id) is { } recipe
                && (categoryId is null || recipe.CategoryId == categoryId)
                && RecipeSearch.Matches(recipe, text),
            _ when categoryId is not null => false,
            { MambenoRecipe: { } recipe } => RecipeSearch.Matches(recipe, text),
            _ => RecipeSearch.Matches(dish.Title, text),
        }));
    }

    /// <summary>The family's own dish with the same title (case and spacing ignored) – the search field's "Brug »…«" then isn't needed.</summary>
    public static EatenDish? OwnDish(IEnumerable<EatenDish> eaten, string title)
    {
        ArgumentNullException.ThrowIfNull(eaten);
        var key = Inspiration.TitleKey(title);
        return eaten.FirstOrDefault(d => d.RecipeId is null && d.MambenoRecipe is null && Inspiration.TitleKey(d.Title) == key);
    }

    /// <summary>The same dish: the book's id, Mambeno's id, or the own dish's title.</summary>
    private static string Key(DinnerDto dish) => Key(dish.RecipeId, dish.MambenoRecipe, dish.Title);

    private static string Key(EatenDish dish) => Key(dish.RecipeId, dish.MambenoRecipe, dish.Title);

    private static string Key(int? recipeId, RecipeDto? mambenoRecipe, string title) =>
        recipeId is { } id ? $"book:{id}"
        : mambenoRecipe?.MambenoId is { } mambenoId ? $"mambeno:{mambenoId}"
        : $"own:{Inspiration.TitleKey(title)}";

    private static IReadOnlyList<EatenDish> Order(IEnumerable<EatenDish> dishes) =>
        [.. dishes.OrderByDescending(d => d.LastEaten).ThenBy(d => d.Title, TitleOrder)];
}
