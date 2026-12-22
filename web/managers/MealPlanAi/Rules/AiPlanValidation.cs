using System.Globalization;
using web.Extensions;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.Recipes.Rules;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// Whether AI's proposal keeps the rules – checked by code, never by the model, so a proposal that breaks them is never saved. The
/// errors are short Danish sentences the agent gets back and can correct the proposal by. Pure functions – unit-tested.
/// </summary>
public static class AiPlanValidation
{
    extension(AiPlanCheck check)
    {
        /// <summary>No errors: the proposal may be saved.</summary>
        public bool IsValid => check.Errors.Count == 0;
    }

    /// <summary>
    /// Checks <paramref name="proposal"/> for the <paramref name="days"/> to fill (<see cref="AiPlanDays.ToFill"/>) with the
    /// <paramref name="reuse"/> plan (<see cref="AiReuse.Plan"/>):
    /// <list type="bullet">
    /// <item>each day to fill has exactly one dish, and no other days are in it,</item>
    /// <item>each dish exists: <paramref name="findTitle"/> gives its title (the book's in the local copy, Mambeno's fetched) – a dish
    /// offered for reuse is known from the plan,</item>
    /// <item>exactly <see cref="AiReusePlan.Needed"/> dishes come from <see cref="AiReusePlan.Offered"/> – at most that many when
    /// <paramref name="reuseAtMost"/> (the family wants ingredients used, and those go first),</item>
    /// <item>no other dish is on the meal plan from last week to the week after (<see cref="AiReusePlan.TakenKeys"/>) or from the 12 weeks
    /// (<see cref="AiReusePlan.RecentKeys"/>), also by title,</item>
    /// <item>and no dish is in the proposal twice.</item>
    /// </list>
    /// </summary>
    public static AiPlanCheck Check(
        AiPlanProposal proposal,
        IReadOnlyCollection<DateOnly> days,
        AiReusePlan reuse,
        Func<AiDishKey, string?> findTitle,
        bool reuseAtMost = false)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(reuse);
        ArgumentNullException.ThrowIfNull(findTitle);

        List<string> errors = [];
        var toFill = days.ToHashSet();
        var offered = reuse.Offered.GroupBy(c => c.Key).ToDictionary(g => g.Key, g => g.First());

        foreach (var date in proposal.Dishes.Select(d => d.Date).Where(d => !toFill.Contains(d)).Distinct().Order())
        {
            errors.Add($"{Day(date)} er ikke en af de dage, der skal udfyldes. Fjern den.");
        }

        var byDay = proposal.Dishes.Where(d => toFill.Contains(d.Date)).GroupBy(d => d.Date).ToDictionary(g => g.Key, g => g.ToList());
        var reused = 0;
        var seenKeys = new HashSet<AiDishKey>();
        var seenTitles = new HashSet<string>();
        foreach (var date in toFill.Order())
        {
            if (!byDay.TryGetValue(date, out var dishes))
            {
                errors.Add($"{Day(date)} mangler en ret.");
                continue;
            }

            if (dishes.Count > 1)
            {
                errors.Add($"{Day(date)} har {dishes.Count} retter. Vælg én.");
            }

            foreach (var dish in dishes)
            {
                var title = offered.TryGetValue(dish.Key, out var candidate) ? candidate.Title : findTitle(dish.Key);
                if (title is null)
                {
                    errors.Add($"Retten {dish.Key.Text} til {Day(date, lower: true)} findes ikke. Brug et id fra søgningen eller fra listen over retter til genbrug.");
                    continue;
                }

                var titleKey = Inspiration.TitleKey(title);
                if (!seenKeys.Add(dish.Key) | !seenTitles.Add(titleKey))
                {
                    errors.Add($"»{title}« står mere end én gang i forslaget. Vælg en anden ret til {Day(date, lower: true)}.");
                    continue;
                }

                if (candidate is not null)
                {
                    reused++;
                }
                else if (reuse.TakenKeys.Contains(dish.Key) || reuse.TakenTitles.Contains(titleKey))
                {
                    errors.Add($"»{title}« står allerede på madplanen fra sidste uge til og med ugen efter den, der planlægges. Vælg en anden ret til {Day(date, lower: true)}.");
                }
                else if (reuse.RecentKeys.Contains(dish.Key) || reuse.RecentTitles.Contains(titleKey))
                {
                    errors.Add($"»{title}« har været på madplanen i de sidste {MealPlanAiRules.ReuseWeeks} uger, men er ikke på listen over retter til genbrug. Vælg en ny ret til {Day(date, lower: true)}.");
                }
            }
        }

        if (reuseAtMost ? reused > reuse.Needed : reused != reuse.Needed)
        {
            var has = $"Forslaget har {reused} {(reused == 1 ? "ret" : "retter")} fra listen over retter til genbrug";
            errors.Add(reuse.Needed == 0 ? "Forslaget må ikke have retter fra listen over retter til genbrug."
                : reuseAtMost ? $"{has}, men må højst have {reuse.Needed}."
                : $"{has}, men skal have præcis {reuse.Needed}.");
        }

        return new AiPlanCheck(errors, reused);
    }

    /// <summary>"Tirsdag 2030-01-08": the day name for people, the ISO date the model writes.</summary>
    public static string Day(DateOnly date, bool lower = false)
    {
        var name = date.ToString("dddd", DanishFormatHelper.Culture);
        return $"{(lower ? name : DanishFormatHelper.Capitalize(name))} {date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
    }
}
