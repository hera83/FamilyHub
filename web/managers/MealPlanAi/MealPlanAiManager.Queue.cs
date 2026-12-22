using System.Diagnostics.CodeAnalysis;
using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Rules;
using web.Managers.MealPlans.Rules;
using web.Repositories.Dinners.Dtos;
using web.Repositories.MealPlanAiPreferences.Dtos;

namespace web.Managers.MealPlanAi;

/// <summary>
/// The jobs: weeks to fill, from the AI button (<see cref="Request"/>) or Sunday's run (<see cref="QueueSundayRunAsync"/>), one at a time
/// in the order asked. <c>MealPlanAiWorker</c> takes them (<see cref="TryTakeJob"/>), lets the agent propose, saves the proposal with
/// the meal plan's manager and reports back (<see cref="CompleteAsync"/>) – managers do not call each other. Sunday's run plans one
/// week at a time and remembers how far it has got in the row (<c>AutoPlannedThrough</c>, <c>LastAutoRun</c>), so a restart goes on
/// where it stopped. The queue and the last outcome are in memory only.
/// </summary>
public sealed partial class MealPlanAiManager
{
    private readonly Lock queueLock = new();
    private readonly List<(DateOnly Week, AiPlanTrigger Trigger, string Ingredients)> queue = [];
    private (DateOnly Week, AiPlanTrigger Trigger, string Ingredients)? current;

    // Wakes the worker: a job asked for, or AI-autoforslag switched on or off.
    private readonly SemaphoreSlim wake = new(0, 1);

    // When Sunday's run tries again after a failure. Read by the worker and the screens: under the queue's lock.
    private DateTimeOffset? retryAt;
    private volatile AiPlanOutcome? lastOutcome;

    private DateTimeOffset? RetryAt
    {
        get
        {
            lock (queueLock)
            {
                return retryAt;
            }
        }
        set
        {
            lock (queueLock)
            {
                retryAt = value;
            }
        }
    }

    public AiPlanOutcome? LastOutcome => lastOutcome;

    public DateTimeOffset? NextSundayRun
    {
        get
        {
            var preference = stored;
            return preference.AutoSuggest && IsConfigured
                ? AiSchedule.NextRun(clock.Now, clock.TimeZone, preference.LastAutoRun)
                : null;
        }
    }

    public DateTimeOffset? NextWake
    {
        get
        {
            var next = NextSundayRun;
            return next is not null && RetryAt is { } retry && retry > clock.Now ? retry : next;
        }
    }

    public bool IsPlanning(DateOnly week)
    {
        var monday = MealPlanRules.WeekStart(week);
        lock (queueLock)
        {
            return current?.Week == monday || queue.Any(job => job.Week == monday);
        }
    }

    public bool Request(DateOnly week, AiPlanTrigger trigger, string? ingredients = null)
    {
        var monday = MealPlanRules.WeekStart(week);

        // Only the AI button has ingredients: Sunday's run fills the week as it always has.
        var text = trigger == AiPlanTrigger.Button ? MealPlanAiRules.CleanIngredients(ingredients) : string.Empty;
        lock (queueLock)
        {
            if (current?.Week == monday || queue.Any(job => job.Week == monday))
            {
                return false;
            }

            queue.Add((monday, trigger, text));
        }

        // Never the ingredients themselves: they are the family's own words.
        logger.LogInformation("Meal plan AI proposal for the week of {Week} asked for ({Trigger}), ingredients {HasIngredients}",
            monday, trigger, text.Length > 0);
        Wake();
        NotifyChanged();
        return true;
    }

    public Task WaitForRequestAsync(CancellationToken cancellationToken) => wake.WaitAsync(cancellationToken);

    public async Task<bool> QueueSundayRunAsync(CancellationToken cancellationToken = default)
    {
        var preference = stored;
        var now = clock.Now;
        if (!preference.AutoSuggest || !IsConfigured || RetryAt > now)
        {
            return false;
        }

        if (AiSchedule.Due(now, clock.TimeZone, preference.LastAutoRun) is not { } sunday)
        {
            return false;
        }

        var weeks = AiSchedule.Weeks(sunday, preference.AutoPlannedThrough, clock.Today);
        if (weeks.Count == 0)
        {
            await SaveRunAsync(row => row with { LastAutoRun = sunday }, cancellationToken);
            logger.LogInformation("Meal plan AI's Sunday run for {Sunday} is done", sunday);
            NotifyChanged();
            return false;
        }

        // One week at a time: a week that fails is tried again before the next, so AutoPlannedThrough never skips a week.
        return Request(weeks[0], AiPlanTrigger.Sunday);
    }

    public bool TryTakeJob([NotNullWhen(true)] out AiPlanJob? job)
    {
        lock (queueLock)
        {
            while (queue.Count > 0)
            {
                var next = queue[0];
                queue.RemoveAt(0);

                // A Sunday job is dropped when the family has switched AI-autoforslag off since it was queued.
                if (next.Trigger == AiPlanTrigger.Sunday && !stored.AutoSuggest)
                {
                    continue;
                }

                current = next;
                job = new AiPlanJob(next.Week, next.Trigger, Settings, next.Ingredients);
                return true;
            }
        }

        job = null;
        return false;
    }

    public async Task<AiPlanOutcome> CompleteAsync(AiPlanJob job, AiPlanResult result, IReadOnlyList<DinnerDto> saved, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(saved);
        var monday = MealPlanRules.WeekStart(job.Week);
        var now = clock.Now;
        var retry = job.Trigger == AiPlanTrigger.Sunday && MealPlanAiRules.ShouldRetry(result.Problem);
        var outcome = new AiPlanOutcome
        {
            Week = monday,
            Trigger = job.Trigger,
            FinishedAt = now,
            Days = result.Days.Count,
            Saved = saved,
            WishesMet = result.WishesMet,
            HasWishes = job.Settings.Wish.Trim().Length > 0,
            HasIngredients = job.Ingredients.Trim().Length > 0,
            Problem = result.Problem,
            RetryAt = retry ? now + MealPlanAiRules.RetryInterval : null,
        };

        try
        {
            if (job.Trigger == AiPlanTrigger.Sunday)
            {
                RetryAt = outcome.RetryAt;
                if (!retry)
                {
                    await SaveRunAsync(row => row with { AutoPlannedThrough = row.AutoPlannedThrough > monday ? row.AutoPlannedThrough : monday }, cancellationToken);
                }
            }
        }
        finally
        {
            lastOutcome = outcome;
            lock (queueLock)
            {
                current = null;
            }

            // Only numbers: never the dishes.
            logger.LogInformation(
                "Meal plan AI saved {Saved} of {Days} days in the week of {Week} ({Trigger}), problem {Problem}, tried again at {RetryAt}",
                saved.Count, result.Days.Count, monday, job.Trigger, result.Problem, outcome.RetryAt);
            NotifyChanged();
        }

        return outcome;
    }

    // Sunday's progress, under the row's lock, so it never overwrites settings saved at the same time.
    private async Task SaveRunAsync(Func<MealPlanAiPreferenceDto, MealPlanAiPreferenceDto> change, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var next = change(stored);
            await preferenceRepository.SaveAsync(next, cancellationToken);
            stored = next;
        }
        finally
        {
            gate.Release();
        }
    }

    private void Wake()
    {
        try
        {
            if (wake.CurrentCount == 0)
            {
                wake.Release();
            }
        }
        catch (SemaphoreFullException)
        {
            // Already awake.
        }
    }
}
