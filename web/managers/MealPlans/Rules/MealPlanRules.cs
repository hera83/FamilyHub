using web.Data.Models;
using web.Extensions;
using web.Repositories.Dinners.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlans.Rules;

/// <summary>The meal plan's rules as pure functions – unit-tested.</summary>
public static class MealPlanRules
{
    /// <summary>Max length of a dish typed by hand ("Rester", "Pizza ude").</summary>
    public const int MaxTitleLength = 100;

    /// <summary>The fewest people the family can cook for.</summary>
    public const int MinServings = 1;

    /// <summary>The most people the family – or one day's dinner – can be for.</summary>
    public const int MaxServings = 20;

    /// <summary>Until the family chooses: most recipes are written for 4, so nothing changes.</summary>
    public const int DefaultServings = 4;

    /// <summary>A stored number within <see cref="MinServings"/>–<see cref="MaxServings"/>; 0 or less (not set yet) is the default.</summary>
    public static int ClampServings(int servings) =>
        servings <= 0 ? DefaultServings : Math.Clamp(servings, MinServings, MaxServings);

    /// <summary>"1 person", "5 personer".</summary>
    public static string ServingsText(int servings) => servings == 1 ? "1 person" : $"{servings} personer";

    extension(DinnerDto dish)
    {
        /// <summary>A recipe from the recipe book, not the family's own text.</summary>
        public bool IsFromRecipeBook => dish.RecipeId is not null;

        /// <summary>A recipe from Mambeno, kept with the dish (it is not in the recipe book).</summary>
        public bool IsFromMambeno => dish.MambenoRecipe is not null;

        /// <summary>
        /// The same dish on the same day and course as <paramref name="other"/>: the same recipe (the book's or Mambeno's) and title. The
        /// number of people does not count, so a dish whose "Mad til" was changed is still the same dish.
        /// </summary>
        public bool IsSameDishAs(DinnerDto other) =>
            dish.Date == other.Date && dish.Course == other.Course && dish.RecipeId == other.RecipeId
            && dish.MambenoRecipe?.MambenoId == other.MambenoRecipe?.MambenoId && string.Equals(dish.Title, other.Title, StringComparison.Ordinal);

        /// <summary>
        /// The dish's recipe: Mambeno's, kept with the dish, or the recipe book's, looked up with <paramref name="findInBook"/>
        /// (<c>IRecipeManager.Find</c>). Null for the family's own text, or a recipe the book no longer has (or has not fetched yet).
        /// </summary>
        public RecipeDto? RecipeFrom(Func<int, RecipeDto?> findInBook) =>
            dish.MambenoRecipe ?? (dish.RecipeId is { } id ? findInBook(id) : null);

        /// <summary>
        /// How many people the dish is for: the day's own number, or <paramref name="family"/> (<c>IMealPlanManager.Servings</c>) when
        /// the day has none. A stored number outside the limits is kept within them.
        /// </summary>
        public int ServingsOr(int family) =>
            dish.Servings is > 0 and var own ? Math.Clamp(own, MinServings, MaxServings) : family;
    }

    /// <summary>The day's own number of people (the same on every course), or null when the day follows the family's number.</summary>
    public static int? DayOverride(IEnumerable<DinnerDto> dishes) =>
        dishes.Select(d => d.Servings).FirstOrDefault(s => s is > 0) is { } own ? Math.Clamp(own, MinServings, MaxServings) : null;

    /// <summary>How many people the day's dinner is for: its own number, or <paramref name="family"/>.</summary>
    public static int DayServings(IEnumerable<DinnerDto> dishes, int family) => DayOverride(dishes) ?? family;

    /// <summary>
    /// The number a dish is saved with, so the day keeps one number: the day's other courses decide; on a day with no other courses
    /// the dish keeps its own (a removed dish put back) or the one of the dish it replaces ("Skift ret").
    /// </summary>
    public static int? ServingsWhenSaved(DinnerDto dish, IReadOnlyCollection<DinnerDto> day)
    {
        var others = day.Where(d => d.Date == dish.Date && d.Course != dish.Course).ToList();
        if (others.Count > 0)
        {
            return DayOverride(others);
        }

        return dish.Servings ?? day.FirstOrDefault(d => d.Date == dish.Date && d.Course == dish.Course)?.Servings;
    }

    /// <summary>
    /// What a day's number of people is saved as: within the limits, and null when it is the family's number, so the day follows the
    /// family if that changes later.
    /// </summary>
    public static int? StoredDayServings(int servings, int family)
    {
        var clamped = Math.Clamp(servings, MinServings, MaxServings);
        return clamped == family ? null : clamped;
    }

    /// <summary>Trimmed, single spaces, capital first letter, at most <see cref="MaxTitleLength"/> characters. Null when nothing is left.</summary>
    public static string? CleanTitle(string? title)
    {
        var text = string.Join(' ', (title ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return text.Length == 0 ? null : DanishFormatHelper.Capitalize(Limit(text, MaxTitleLength));
    }

    /// <summary>At most <paramref name="max"/> characters, without a trailing space.</summary>
    public static string Limit(string text, int max) => text.Length <= max ? text : text[..max].TrimEnd();

    /// <summary>Monday of the (Danish, ISO) week containing <paramref name="date"/>.</summary>
    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    /// <summary>Monday to Sunday of the week containing <paramref name="date"/>.</summary>
    public static IReadOnlyList<DateOnly> WeekDays(DateOnly date)
    {
        var monday = WeekStart(date);
        return [.. Enumerable.Range(0, 7).Select(monday.AddDays)];
    }

    /// <summary>Tonight's dinner shows on the home screen from this time in the morning …</summary>
    public static readonly TimeOnly TonightFrom = new(6, 0);

    /// <summary>… until this time, when the family has eaten.</summary>
    public static readonly TimeOnly TonightUntil = new(19, 0);

    /// <summary>The home screen shows today's dinner between 06:00 and 19:00.</summary>
    public static bool ShowTonight(TimeOnly now) => now >= TonightFrom && now < TonightUntil;

    /// <summary>"Uge 40".</summary>
    public static string WeekTitle(DateOnly date) => $"Uge {DanishFormatHelper.WeekNumber(date)}";

    /// <summary>"Denne uge · 28. september – 4. oktober", "Næste uge · …" or just the dates (with the year if it isn't this year).</summary>
    public static string WeekDetail(DateOnly date, DateOnly today)
    {
        var days = WeekDays(date);
        var range = DanishFormatHelper.DayRange(days[0], days[6]);
        if (days[0].Year != today.Year || days[6].Year != today.Year)
        {
            range = days[0].Year == days[6].Year ? $"{range} {days[6].Year}" : range;
        }

        var weeks = (days[0].DayNumber - WeekStart(today).DayNumber) / 7;
        return weeks switch
        {
            0 => $"Denne uge · {range}",
            1 => $"Næste uge · {range}",
            -1 => $"Sidste uge · {range}",
            _ => range,
        };
    }

    /// <summary>
    /// Where the dishes end up when the dinner on <paramref name="from"/> is moved to <paramref name="to"/>: the whole menu
    /// goes to <paramref name="to"/>, and whatever was there goes to <paramref name="from"/> (the days swap).
    /// </summary>
    public static IReadOnlyList<DinnerDto> Move(IEnumerable<DinnerDto> source, IEnumerable<DinnerDto> target, DateOnly from, DateOnly to) =>
        [.. source.Select(d => d with { Date = to }), .. target.Select(d => d with { Date = from })];

    /// <summary>The courses not planned yet, in menu order. Empty = the day's menu is full.</summary>
    public static IReadOnlyList<DinnerCourse> FreeCourses(IEnumerable<DinnerDto> dishes)
    {
        var taken = dishes.Select(d => d.Course).ToHashSet();
        return [.. DinnerCourses.MenuOrder.Where(c => !taken.Contains(c))];
    }

    /// <summary>
    /// The course "Tilføj" suggests: the main course first, then dessert (far more common than a starter), then the extra, then the
    /// starter. Null when the menu is full.
    /// </summary>
    public static DinnerCourse? NextCourse(IEnumerable<DinnerDto> dishes)
    {
        var free = FreeCourses(dishes);
        foreach (var course in new[] { DinnerCourse.Main, DinnerCourse.Dessert, DinnerCourse.Extra, DinnerCourse.Starter })
        {
            if (free.Contains(course))
            {
                return course;
            }
        }

        return null;
    }

    /// <summary>
    /// The dish that stands for the day (home screen): the main course, else the first one planned. Never the extra – it is not dinner,
    /// so a day with only an extra has no headline.
    /// </summary>
    public static DinnerDto? Headline(IReadOnlyList<DinnerDto> dishes) =>
        dishes.FirstOrDefault(d => d.Course == DinnerCourse.Main) ?? dishes.FirstOrDefault(d => d.Course != DinnerCourse.Extra);

    /// <summary>
    /// The recipe book's category that fits a course – "Dessert" for desserts, a "Forret"/"Forretter" category for
    /// starters – so the picker starts there. Null (all recipes) for the main course, or when the book has no such category.
    /// </summary>
    public static int? CategoryFor(DinnerCourse course, IEnumerable<RecipeCategoryDto> categories)
    {
        var word = course switch
        {
            DinnerCourse.Starter => "forret",
            DinnerCourse.Dessert => "dessert",
            _ => null,
        };

        return word is null
            ? null
            : categories.FirstOrDefault(c => c.RecipeCount > 0 && c.Name.Contains(word, StringComparison.OrdinalIgnoreCase))?.Id;
    }
}
