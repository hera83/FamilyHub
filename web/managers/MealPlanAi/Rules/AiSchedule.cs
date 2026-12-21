namespace web.Managers.MealPlanAi.Rules;

/// <summary>
/// Sunday's run (AI-autoforslag): Sunday from 06:00 in the household's time AI fills the week after next, so two weeks are always
/// ready. Reckoned in the household's time zone, so summer time never moves the hour. Pure functions – unit-tested.
/// </summary>
public static class AiSchedule
{
    /// <summary>Before the family gets up, so the week is ready when they see the screen.</summary>
    public static readonly TimeOnly RunAt = new(6, 0);

    /// <summary>
    /// The Sunday of the latest run time that has passed: today on a Sunday from 06:00, else the Sunday before. Also the Sunday to
    /// mark as run when AI-autoforslag is switched on, so the first run is the coming Sunday and not straight away.
    /// </summary>
    public static DateOnly LatestSunday(DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        var today = DateOnly.FromDateTime(local);
        var sunday = today.AddDays(-(int)today.DayOfWeek);
        return sunday == today && TimeOnly.FromDateTime(local) < RunAt ? sunday.AddDays(-7) : sunday;
    }

    /// <summary>
    /// The Sunday to run for now, or null when it has run (<paramref name="lastRun"/>, <c>LastAutoRun</c>). A Sunday the server missed
    /// is run when it is up again; of several only the latest.
    /// </summary>
    public static DateOnly? Due(DateTimeOffset now, TimeZoneInfo zone, DateOnly? lastRun)
    {
        var latest = LatestSunday(now, zone);
        return lastRun is { } last && last >= latest ? null : latest;
    }

    /// <summary>
    /// The weeks (Mondays) a run for <paramref name="sunday"/> plans: next week and the week after, except weeks planned automatically
    /// before (up to and including <paramref name="plannedThrough"/>, <c>AutoPlannedThrough</c>) – so the first run plans both, and
    /// every run after only the week after next. A week that is over by <paramref name="today"/> is never planned.
    /// </summary>
    public static IReadOnlyList<DateOnly> Weeks(DateOnly sunday, DateOnly? plannedThrough, DateOnly today)
    {
        if (sunday.DayOfWeek != DayOfWeek.Sunday)
        {
            throw new ArgumentException("Sunday's run needs a Sunday.", nameof(sunday));
        }

        DateOnly[] weeks = [sunday.AddDays(1), sunday.AddDays(8)];
        return [.. weeks.Where(monday => (plannedThrough is null || monday > plannedThrough) && monday.AddDays(6) >= today)];
    }

    /// <summary>
    /// When the next run is: now when one is due, else the Sunday after the latest run at 06:00 in the household's time.
    /// </summary>
    public static DateTimeOffset NextRun(DateTimeOffset now, TimeZoneInfo zone, DateOnly? lastRun)
    {
        var latest = LatestSunday(now, zone);
        if (lastRun is null || lastRun < latest)
        {
            return now;
        }

        return At(lastRun.Value.AddDays(7), zone);
    }

    /// <summary>06:00 on <paramref name="day"/> in the household's time, with the offset of that day (summer or winter time).</summary>
    public static DateTimeOffset At(DateOnly day, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var local = day.ToDateTime(RunAt, DateTimeKind.Unspecified);

        // A time that doesn't exist on the day the clocks go forward is moved past the gap (never 06:00 in Denmark).
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(15);
        }

        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
