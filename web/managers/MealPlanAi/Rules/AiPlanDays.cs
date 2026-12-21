using web.Data.Models;
using web.Managers.MealPlans.Rules;
using web.Repositories.Dinners.Dtos;

namespace web.Managers.MealPlanAi.Rules;

/// <summary>Which days of a week AI fills – pure functions, unit-tested.</summary>
public static class AiPlanDays
{
    /// <summary>
    /// The days in the week containing <paramref name="week"/> that have no main course and haven't been eaten yet: from today – today
    /// only until <see cref="MealPlanRules.TonightUntil"/> (19:00), when the family has eaten. A day with only a starter or a dessert is
    /// filled too. A week that is over has none. <paramref name="today"/> and <paramref name="now"/> are the household's time.
    /// </summary>
    public static IReadOnlyList<DateOnly> ToFill(DateOnly week, IEnumerable<DinnerDto> dishes, DateOnly today, TimeOnly now)
    {
        ArgumentNullException.ThrowIfNull(dishes);
        var planned = dishes.Where(d => d.Course == DinnerCourse.Main).Select(d => d.Date).ToHashSet();
        return [.. MealPlanRules.WeekDays(week).Where(day => !planned.Contains(day) && IsAhead(day, today, now))];
    }

    /// <summary>The day's dinner hasn't been eaten yet: a later day, or today before 19:00.</summary>
    public static bool IsAhead(DateOnly day, DateOnly today, TimeOnly now) =>
        day > today || (day == today && now < MealPlanRules.TonightUntil);
}
