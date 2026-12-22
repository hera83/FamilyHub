using web.Data.Models;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlans.Dtos;
using web.Managers.MealPlans.Rules;
using web.Managers.Recipes.Rules;
using web.Repositories.Dinners.Dtos;
using web.Repositories.RecipeBookSnapshots.Dtos;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// Genbrug: which dishes from the last 12 weeks AI may use again, and how many – pure functions, unit-tested. The same dish is known as
/// in "fået før" (<see cref="DinnerHistory"/>): the book's id, Mambeno's id or the family's own dish's title, and a dish from Mambeno (or
/// the family's own) with the title of a recipe in the book is the book's.
/// </summary>
public static class AiReuse
{
    /// <summary>The first day a reused dish can come from: this week's Monday minus 12 weeks.</summary>
    public static DateOnly WindowStart(DateOnly today) =>
        MealPlanRules.WeekStart(today).AddDays(-7 * MealPlanAiRules.ReuseWeeks);

    /// <summary>Last week's Monday: the 12 weeks end the day before, and from here the family has just had the dishes.</summary>
    public static DateOnly RecentFrom(DateOnly today) => MealPlanRules.WeekStart(today).AddDays(-7);

    /// <summary>
    /// The Sunday of the week after the week containing <paramref name="week"/>: the meal plan from <see cref="WindowStart"/> to here
    /// is what <see cref="Plan"/> needs, for a dish in the week after is taken too.
    /// </summary>
    public static DateOnly ReadThrough(DateOnly week) => MealPlanRules.WeekStart(week).AddDays(13);

    /// <summary>
    /// What AI may reuse in the week containing <paramref name="week"/>, filling <paramref name="emptyDays"/> days:
    /// <list type="bullet">
    /// <item>Candidates: dishes that were a main course from <see cref="WindowStart"/> to the day before <see cref="RecentFrom"/>, from
    /// the sources the family lets AI take from (<paramref name="settings"/>): the book's recipes, Mambeno's recipes and the family's
    /// own dishes without a recipe ("Pizza ude"), numbered "egen:1", "egen:2" in the order offered. Never a book recipe the book no
    /// longer has.</item>
    /// <item>Taken: everything on the meal plan from last week's Monday to the end of the week after (<see cref="ReadThrough"/>) –
    /// also coming weeks already planned and the family's own choices – so no dish is in the week before, the same week or the week
    /// after.</item>
    /// <item>Order: fewest days first, then longest since, then at random (<paramref name="random"/>).</item>
    /// <item>Needed: Genbrug counts the whole week, so the week's main courses that are dishes from the 12 weeks count, whatever their
    /// source; at most the empty days and the candidates there are (the rest become new dishes).</item>
    /// <item>Offered: the least chosen candidates – twice as many as needed (at least 2 more), or all – so AI can follow the wishes
    /// and still take the rarest.</item>
    /// </list>
    /// <paramref name="dishes"/> is the meal plan from <see cref="WindowStart"/> to <see cref="ReadThrough"/> (more is ignored), and
    /// <paramref name="book"/> the whole recipe book, also when AI may not take from it: the taken and the 12 weeks know every dish.
    /// </summary>
    public static AiReusePlan Plan(
        DateOnly week,
        IEnumerable<DinnerDto> dishes,
        IEnumerable<RecipeDto> book,
        DateOnly today,
        MealPlanAiSettings settings,
        int emptyDays,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(random);

        var all = dishes.ToList();
        var recipes = book.ToList();
        var windowStart = WindowStart(today);
        var recentFrom = RecentFrom(today);
        var monday = MealPlanRules.WeekStart(week);
        var sunday = monday.AddDays(6);
        var takenThrough = ReadThrough(week);

        IReadOnlyList<EatenDish> Resolved(Func<DinnerDto, bool> include) =>
            DinnerHistory.Resolve(DinnerHistory.Group(all.Where(include)), recipes);

        var recent = Resolved(d => d.Course == DinnerCourse.Main && d.Date >= windowStart && d.Date < recentFrom);
        var taken = Resolved(d => d.Date >= recentFrom && d.Date <= takenThrough);
        var weekMains = Resolved(d => d.Course == DinnerCourse.Main && d.Date >= monday && d.Date <= sunday);

        // An own dish gets its number below, once the order is known.
        var candidates = recent
            .Select(dish => AiDishKeys.Of(dish) is { } key
                ? new AiReuseCandidate(key, dish.Title, dish.Times, dish.LastEaten, dish.MambenoRecipe)
                : new AiReuseCandidate(new AiDishKey(AiDishSource.Own, 0), dish.Title, dish.Times, dish.LastEaten))
            .Where(c => c.Key.Source switch
            {
                AiDishSource.Book => settings.UseRecipeBook,
                AiDishSource.Mambeno => settings.UseMambeno,
                _ => settings.UseOwnDishes,
            })
            .ToList();

        var takenKeys = taken.Select(AiDishKeys.Of).OfType<AiDishKey>().ToHashSet();
        var takenTitles = taken.Select(d => Inspiration.TitleKey(d.Title)).ToHashSet();
        var recentKeys = recent.Select(AiDishKeys.Of).OfType<AiDishKey>().ToHashSet();
        var recentTitles = recent.Select(d => Inspiration.TitleKey(d.Title)).ToHashSet();

        var alreadyReused = weekMains
            .Where(d => (AiDishKeys.Of(d) is { } key && recentKeys.Contains(key)) || recentTitles.Contains(Inspiration.TitleKey(d.Title)))
            .Sum(d => d.Times);

        var shuffled = candidates
            .Where(c => !takenKeys.Contains(c.Key) && !takenTitles.Contains(Inspiration.TitleKey(c.Title)))
            .ToArray();
        random.Shuffle(shuffled);

        // OrderBy is stable, so candidates with the same number of days and the same last day keep the random order.
        var own = 0;
        var available = shuffled.OrderBy(c => c.Times).ThenBy(c => c.LastEaten)
            .Select(c => c.Key.Source == AiDishSource.Own ? c with { Key = new AiDishKey(AiDishSource.Own, ++own) } : c)
            .ToList();
        var reuse = Math.Clamp(settings.ReuseCount, MealPlanAiRules.MinReuse, MealPlanAiRules.MaxReuse);
        var needed = Math.Min(Math.Clamp(reuse - alreadyReused, 0, Math.Max(emptyDays, 0)), available.Count);

        return new AiReusePlan
        {
            Needed = needed,
            AlreadyReused = alreadyReused,
            Offered = needed == 0 ? [] : [.. available.Take(Math.Max(2 * needed, needed + 2))],
            Available = available.Count,
            TakenKeys = takenKeys,
            TakenTitles = takenTitles,
            RecentKeys = recentKeys,
            RecentTitles = recentTitles,
        };
    }
}
