using System.Globalization;
using web.Extensions;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.Recipes.Dtos;
using web.Managers.Recipes.Rules;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// The dishes as the agent sees them: one short line each ("mambeno:345 · Pasta med kylling · 30 min · kylling, pasta, fløde"),
/// never whole recipes – ten recipes from Mambeno are about 30,000 tokens, more than a small model's context. Also the search in the
/// recipe book and which hits the agent may use at all. Pure functions – unit-tested.
/// </summary>
public static class AiRecipeLines
{
    /// <summary>The most ingredient names on a line.</summary>
    public const int MaxIngredients = 5;

    /// <summary>The most ingredient names per dish in the wish review when the family wants ingredients used: so it can see them.</summary>
    public const int MaxReviewIngredients = 15;

    // Words in the family's ingredients that say nothing about what the ingredient is ("lidt hakket svinekød fra fryseren").
    private static readonly HashSet<string> FillerWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "og", "eller", "samt", "også", "med", "fra", "til", "har", "der", "som", "skal", "gerne", "vil", "bruge", "bruges", "brugt",
        "lidt", "noget", "nogle", "nogen", "rest", "rester", "resten", "halv", "halvt", "hel", "helt", "hele", "pakke", "pakker",
        "pose", "poser", "bakke", "bakker", "dåse", "dåser", "glas", "stk", "gram", "kilo", "liter", "frisk", "friske", "frossen",
        "frosne", "hakket", "hakkede", "fryseren", "køleskabet", "frysen", "køl", "vores", "jeg", "vi",
    };

    private const int MaxTitleLength = 80;
    private const int MaxNameLength = 30;
    private const string Separator = " · ";

    // A category for dinners has one of these in its name (case ignored): the family's book has "Aftensmad", Mambeno too.
    private static readonly string[] DinnerWords = ["aftensmad", "hovedret"];

    /// <summary>What the model is told about the family's own dish: there is nothing more to know.</summary>
    public const string OwnDishText = "egen ret uden opskrift";

    /// <summary>
    /// A recipe in the book AI may suggest as a new dinner: its category is one for dinners ("Aftensmad", "Hovedretter"). Only dinners –
    /// a list of what is not a dinner (desserts, cakes, sweets, Christmas sides …) is never complete. No category = not a dinner.
    /// </summary>
    public static bool IsDinner(RecipeDto recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return IsDinnerCategory(recipe.Category);
    }

    /// <summary>A recipe from Mambeno in Mambeno's category for dinners: <paramref name="dinnerCategory"/>, or one named for dinners.</summary>
    public static bool IsMambenoDinner(MambenoRecipe recipe, int? dinnerCategory)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return recipe.Categories.Any(c => (dinnerCategory is { } id && c.Id == id) || IsDinnerCategory(c.Name));
    }

    private static bool IsDinnerCategory(string? name) =>
        !string.IsNullOrWhiteSpace(name) && DinnerWords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The book's dinners matching every word of <paramref name="query"/> (title, category, notes or an ingredient, case ignored also
    /// for æ, ø and å) and at most <paramref name="maxMinutes"/> minutes (unknown time is left out, as Mambeno does). No words = all.
    /// </summary>
    public static IReadOnlyList<RecipeDto> SearchBook(IEnumerable<RecipeDto> book, string? query, int? maxMinutes)
    {
        ArgumentNullException.ThrowIfNull(book);
        var words = Words(query);
        return
        [
            .. book.Where(r => r.MambenoId is null && IsDinner(r))
                .Where(r => words.All(word => RecipeSearch.Matches(r, word)))
                .Where(r => maxMinutes is not { } max || (r.TotalTimeMinutes > 0 && r.TotalTimeMinutes <= max)),
        ];
    }

    /// <summary>The words of a search, without spaces and punctuation around them.</summary>
    public static IReadOnlyList<string> Words(string? query) =>
        [.. (query ?? string.Empty).Split([' ', ',', ';', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(w => w.Trim('"', '\'', '.', '»', '«', '(', ')')).Where(w => w.Length > 0)];

    /// <summary>
    /// The words of the ingredients the family wants used, to show the matching ingredients first on a dish's line: "lidt hakket
    /// svinekød og et spidskål" gives "svinekød" and "spidskål". Filler words, numbers and words under 3 letters are left out.
    /// </summary>
    public static IReadOnlyList<string> IngredientWords(string? ingredients) =>
        [.. (ingredients ?? string.Empty).Split([' ', '\n', '\t', ',', ';', '/', '.', ':', '-', '+', '&', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim('"', '\'', '»', '«', '(', ')').ToLower(DanishFormatHelper.Culture))
            .Where(w => w.Length >= 3 && !w.Any(char.IsDigit) && !FillerWords.Contains(w))
            .Distinct()];

    /// <summary>
    /// The lines a search gives the agent: at most <paramref name="bookLines"/> of the book's hits, then Mambeno's, at most
    /// <paramref name="maxLines"/> in all. Dishes the agent may not use are left out: on the meal plan from last week to the week
    /// after or in the 12 weeks (they would be refused) and the ones offered for reuse (the task lists them). A recipe from Mambeno the
    /// book has (same title) is the book's, and no dish is there twice. <paramref name="random"/> varies the book's hits. The
    /// ingredients matching <paramref name="first"/> (the family's ingredients) come first on each line.
    /// </summary>
    public static IReadOnlyList<string> Results(
        IReadOnlyList<RecipeDto> bookHits,
        IReadOnlyList<MambenoRecipe> mambenoHits,
        IReadOnlyList<RecipeDto> book,
        AiReusePlan reuse,
        Random random,
        int bookLines,
        int maxLines,
        IReadOnlyCollection<string>? first = null)
    {
        ArgumentNullException.ThrowIfNull(bookHits);
        ArgumentNullException.ThrowIfNull(mambenoHits);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(reuse);
        ArgumentNullException.ThrowIfNull(random);

        var offered = reuse.Offered.Select(c => c.Key).ToHashSet();
        var offeredTitles = reuse.Offered.Select(c => Inspiration.TitleKey(c.Title)).ToHashSet();
        var seen = new HashSet<string>();
        bool Usable(AiDishKey key, string title)
        {
            var titleKey = Inspiration.TitleKey(title);
            return !offered.Contains(key) && !offeredTitles.Contains(titleKey)
                && !reuse.TakenKeys.Contains(key) && !reuse.TakenTitles.Contains(titleKey)
                && !reuse.RecentKeys.Contains(key) && !reuse.RecentTitles.Contains(titleKey)
                && seen.Add(titleKey);
        }

        List<string> lines = [];
        var fromBook = bookHits.ToArray();
        random.Shuffle(fromBook);
        foreach (var recipe in fromBook.Where(r => Usable(AiDishKeys.Of(r), r.Title)).Take(Math.Max(0, bookLines)))
        {
            lines.Add(Line(recipe, first));
        }

        foreach (var recipe in mambenoHits)
        {
            if (lines.Count >= maxLines)
            {
                break;
            }

            if (Inspiration.FindInBook(recipe, book) is { } own)
            {
                if (IsDinner(own) && Usable(AiDishKeys.Of(own), own.Title))
                {
                    lines.Add(Line(own, first));
                }
            }
            else if (Usable(new AiDishKey(AiDishSource.Mambeno, recipe.Id), recipe.Title))
            {
                lines.Add(Line(recipe, first));
            }
        }

        return [.. lines.Take(Math.Max(0, maxLines))];
    }

    /// <summary>
    /// "bog:12 · Lasagne · Pasta · 1 t 10 min · oksekød, tomat, …" – a recipe from the book (or kept with a dish). The ingredients
    /// matching <paramref name="first"/> come first.
    /// </summary>
    public static string Line(RecipeDto recipe, IReadOnlyCollection<string>? first = null)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return Join(AiDishKeys.Of(recipe).Text, Cut(recipe.Title, MaxTitleLength), Facts(recipe, first, MaxIngredients));
    }

    /// <summary>"mambeno:345 · Pasta med kylling · Pasta, Kylling · 30 min · kylling, pasta, …". The ingredients matching <paramref name="first"/> come first.</summary>
    public static string Line(MambenoRecipe recipe, IReadOnlyCollection<string>? first = null)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var categories = recipe.Categories.Select(c => c.Name)
            .Where(name => !name.Equals(recipe.Category, StringComparison.OrdinalIgnoreCase) && !name.Contains("aftensmad", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToList();
        return Join(
            new AiDishKey(AiDishSource.Mambeno, recipe.Id).Text,
            Cut(recipe.Title, MaxTitleLength),
            categories.Count > 0 ? string.Join(", ", categories) : null,
            Minutes(recipe.TotalTimeMinutes),
            Ingredients(recipe.Ingredients.Select(i => i.Name), first, MaxIngredients));
    }

    /// <summary>
    /// "bog:12 · Lasagne · fået 2 gange, sidst 4. nov. 2029 · Pasta · …" – a dish offered for reuse, with what the book (or the dish's
    /// saved recipe from Mambeno) says about it when it is known. The family's own dish says so: "egen:1 · Pizza ude · fået 1 gang,
    /// sidst … · egen ret uden opskrift". The ingredients matching <paramref name="first"/> (the family's ingredients) come first.
    /// </summary>
    public static string Line(AiReuseCandidate candidate, RecipeDto? recipe, IReadOnlyCollection<string>? first = null)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        var times = candidate.Times == 1 ? "fået 1 gang" : $"fået {candidate.Times} gange";
        var eaten = $"{times}, sidst {candidate.LastEaten.ToString("d. MMM yyyy", DanishFormatHelper.Culture)}";
        return Join(
            candidate.Key.Text,
            Cut(recipe?.Title ?? candidate.Title, MaxTitleLength),
            eaten,
            candidate.Key.Source == AiDishSource.Own ? OwnDishText : recipe is null ? null : Facts(recipe, first, MaxIngredients));
    }

    /// <summary>
    /// "Lasagne · Pasta · 1 t 10 min · oksekød, tomat, …" – what the dish is, without the id (for the wish review). With
    /// <paramref name="allIngredients"/> (the family wants ingredients used) up to <see cref="MaxReviewIngredients"/> ingredients, so
    /// the review can see whether they are used.
    /// </summary>
    public static string Describe(RecipeDto recipe, bool allIngredients = false)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        return Join(Cut(recipe.Title, MaxTitleLength), Facts(recipe, null, allIngredients ? MaxReviewIngredients : MaxIngredients));
    }

    // The book's category, unless it is the one for dinners: every new dish is from it, so it only costs tokens (as on Mambeno's lines).
    private static string? Facts(RecipeDto recipe, IReadOnlyCollection<string>? first, int max)
    {
        var facts = Join(
            recipe.Category.Length > 0 && recipe.MambenoId is null && !IsDinnerCategory(recipe.Category) ? recipe.Category.Trim() : null,
            Minutes(recipe.TotalTimeMinutes),
            Ingredients(recipe.Ingredients.Select(i => i.Name), first, max));
        return facts.Length > 0 ? facts : null;
    }

    private static string? Minutes(int minutes) =>
        minutes > 0 ? $"{minutes.ToString(CultureInfo.InvariantCulture)} min" : null;

    // Sub-headings ("Dressing:") are left out, and every name only once. The names matching one of the words in first come first
    // (else in the recipe's order), so the ingredient the search or the family asked for is on the line.
    private static string? Ingredients(IEnumerable<string> names, IReadOnlyCollection<string>? first, int max)
    {
        var all = names.Select(n => n.Trim()).Where(n => n.Length > 0 && !n.EndsWith(':')).Distinct(StringComparer.OrdinalIgnoreCase);
        if (first is { Count: > 0 })
        {
            all = all.OrderBy(n => first.Any(word => Related(n, word)) ? 0 : 1);
        }

        var list = all.Take(max + 1).Select(n => Cut(n, MaxNameLength)).ToList();
        if (list.Count == 0)
        {
            return null;
        }

        return list.Count > max ? string.Join(", ", list.Take(max)) + ", …" : string.Join(", ", list);
    }

    // "Kyllingeinderlår" for "kylling" and "kylling" for "kyllingeinderlår" (case ignored, also æ, ø and å): only for the order.
    private static bool Related(string name, string word) =>
        RecipeSearch.Matches(name, word) || (name.Length >= 4 && RecipeSearch.Matches(word, name));

    private static string Join(params string?[] parts) =>
        string.Join(Separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    private static string Cut(string text, int max)
    {
        var line = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length <= max ? line : line[..max].TrimEnd() + "…";
    }
}
