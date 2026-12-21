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
/// in "fået før" (<see cref="DinnerHistory"/>): the book's id, Mambeno's id, and a dish from Mambeno (or the family's own) with the title
/// of a recipe in the book is the book's.
/// </summary>
public static class AiReuse
{
    /// <summary>The first day a reused dish can come from: this week's Monday minus 12 weeks.</summary>
    public static DateOnly WindowStart(DateOnly today) =>
        MealPlanRules.WeekStart(today).AddDays(-7 * MealPlanAiRules.ReuseWeeks);

    /// <summary>Last week's Monday: the 12 weeks end the day before, and from here the family has just had the dishes.</summary>
    public static DateOnly RecentFrom(DateOnly today) => MealPlanRules.WeekStart(today).AddDays(-7);

    /// <summary>The meal plan from <see cref="WindowStart"/> to <see cref="ReadThrough"/> is what <see cref="Plan"/> needs.</summary>
    public static DateOnly ReadThrough(DateOnly week) => MealPlanRules.WeekStart(week).AddDays(6);

    /// <summary>
    /// What AI may reuse in the week containing <paramref name="week"/>, filling <paramref name="emptyDays"/> days:
    /// <list type="bullet">
    /// <item>Candidates: recipes (the book's or Mambeno's) that were a main course from <see cref="WindowStart"/> to the day before
    /// <see cref="RecentFrom"/>. The family's own dishes ("Rester") never, nor a book recipe the book no longer has.</item>
    /// <item>Taken: everything on the meal plan from last week's Monday to the end of the week – also coming weeks already planned –
    /// so no dish comes two weeks in a row.</item>
    /// <item>Order: fewest days first, then longest since, then at random (<paramref name="random"/>).</item>
    /// <item>Needed: Genbrug counts the whole week, so the week's own reused main courses count; at most the empty days and the
    /// candidates there are (the rest become new dishes).</item>
    /// <item>Offered: the least chosen candidates – twice as many as needed (at least 2 more), or all – so AI can follow the wishes
    /// and still take the rarest.</item>
    /// </list>
    /// <paramref name="dishes"/> is the meal plan from <see cref="WindowStart"/> to <see cref="ReadThrough"/> (more is ignored).
    /// </summary>
    public static AiReusePlan Plan(
        DateOnly week,
        IEnumerable<DinnerDto> dishes,
        IEnumerable<RecipeDto> book,
        DateOnly today,
        int reuseCount,
        int emptyDays,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(random);

        var all = dishes.ToList();
        var recipes = book.ToList();
        var windowStart = WindowStart(today);
        var recentFrom = RecentFrom(today);
        var monday = MealPlanRules.WeekStart(week);
        var sunday = ReadThrough(week);

        IReadOnlyList<EatenDish> Resolved(Func<DinnerDto, bool> include) =>
            DinnerHistory.Resolve(DinnerHistory.Group(all.Where(include)), recipes);

        var recent = Resolved(d => d.Course == DinnerCourse.Main && d.Date >= windowStart && d.Date < recentFrom);
        var taken = Resolved(d => d.Date >= recentFrom && d.Date <= sunday);
        var weekMains = Resolved(d => d.Course == DinnerCourse.Main && d.Date >= monday && d.Date <= sunday);

        var candidates = recent
            .Select(dish => AiDishKeys.Of(dish) is { } key
                ? new AiReuseCandidate(key, dish.Title, dish.Times, dish.LastEaten, dish.MambenoRecipe)
                : null)
            .OfType<AiReuseCandidate>()
            .ToList();

        var takenKeys = taken.Select(AiDishKeys.Of).OfType<AiDishKey>().ToHashSet();
        var takenTitles = taken.Select(d => Inspiration.TitleKey(d.Title)).ToHashSet();
        var candidateKeys = candidates.Select(c => c.Key).ToHashSet();
        var candidateTitles = candidates.Select(c => Inspiration.TitleKey(c.Title)).ToHashSet();

        var alreadyReused = weekMains
            .Where(d => (AiDishKeys.Of(d) is { } key && candidateKeys.Contains(key)) || candidateTitles.Contains(Inspiration.TitleKey(d.Title)))
            .Sum(d => d.Times);

        var shuffled = candidates
            .Where(c => !takenKeys.Contains(c.Key) && !takenTitles.Contains(Inspiration.TitleKey(c.Title)))
            .ToArray();
        random.Shuffle(shuffled);

        // OrderBy is stable, so candidates with the same number of days and the same last day keep the random order.
        var available = shuffled.OrderBy(c => c.Times).ThenBy(c => c.LastEaten).ToList();
        var reuse = Math.Clamp(reuseCount, MealPlanAiRules.MinReuse, MealPlanAiRules.MaxReuse);
        var needed = Math.Min(Math.Clamp(reuse - alreadyReused, 0, Math.Max(emptyDays, 0)), available.Count);

        return new AiReusePlan
        {
            Needed = needed,
            AlreadyReused = alreadyReused,
            Offered = needed == 0 ? [] : [.. available.Take(Math.Max(2 * needed, needed + 2))],
            Available = available.Count,
            TakenKeys = takenKeys,
            TakenTitles = takenTitles,
            RecentKeys = candidateKeys,
            RecentTitles = recent.Select(d => Inspiration.TitleKey(d.Title)).ToHashSet(),
        };
    }
}
