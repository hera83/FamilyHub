using web.Managers.MealPlanAi.Dtos;
using web.Managers.MealPlanAi.Interfaces;
using web.Managers.MealPlans.Dtos;
using web.Managers.MealPlans.Interfaces;
using web.Managers.Recipes.Interfaces;
using web.Repositories.Dinners.Dtos;

namespace web.BgWorkers;

/// <summary>
/// AI's jobs on the meal plan: Sunday's run (AI-autoforslag, 06:00 in the household's time) and the weeks the AI button asks for, one at
/// a time. Each job: the agent proposes (<c>IMealPlanAiManager.ProposeAsync</c> with the recipe book from <c>IRecipeManager.Recipes</c>),
/// the meal plan's manager saves the dishes on days that are still empty (<c>FillEmptyDaysAsync</c>), and the AI manager is told how
/// it went (<c>CompleteAsync</c>) – the worker holds the three managers together, because managers do not call each other. Waits for
/// the next Sunday, a retry or a request, and can be woken (the project's deviation 7). The managers are singletons (deviation 4).
/// </summary>
public class MealPlanAiWorker(
    IMealPlanAiManager aiManager,
    IMealPlanManager mealPlanManager,
    IRecipeManager recipeManager,
    TimeProvider timeProvider,
    ILogger<MealPlanAiWorker> logger) : BackgroundService
{
    /// <summary>The longest wait without being woken, so a server set up later (the configuration is read at every call) is noticed.</summary>
    public static readonly TimeSpan MaxWait = TimeSpan.FromHours(1);

    /// <summary>The shortest wait, so a round that does nothing (or fails, e.g. the database) never spins.</summary>
    public static readonly TimeSpan MinWait = TimeSpan.FromSeconds(10);

    /// <summary>The wait after a round that failed.</summary>
    public static readonly TimeSpan ErrorWait = TimeSpan.FromMinutes(1);

    /// <summary>How long to wait until <paramref name="next"/> (null = only when woken), within the limits.</summary>
    public static TimeSpan WaitTime(DateTimeOffset? next, DateTimeOffset now, bool failed)
    {
        var wait = next is { } at ? at - now : MaxWait;
        wait = wait < MinWait ? MinWait : wait > MaxWait ? MaxWait : wait;
        return failed && wait < ErrorWait ? ErrorWait : wait;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var failed = false;
            try
            {
                // Sunday's run asks for one week at a time, so it is checked again after every job.
                while (true)
                {
                    await aiManager.QueueSundayRunAsync(stoppingToken);
                    if (!aiManager.TryTakeJob(out var job))
                    {
                        break;
                    }

                    await RunAsync(job, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Never let the worker die – the next round may well succeed.
                failed = true;
                logger.LogError(ex, "{Worker} failed", nameof(MealPlanAiWorker));
            }

            try
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                var delay = WaitTime(aiManager.NextWake, timeProvider.GetUtcNow(), failed);
                await Task.WhenAny(Task.Delay(delay, timeProvider, wait.Token), aiManager.WaitForRequestAsync(wait.Token));
                await wait.CancelAsync();
                stoppingToken.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task RunAsync(AiPlanJob job, CancellationToken stoppingToken)
    {
        AiPlanResult? result = null;
        IReadOnlyList<DinnerDto> saved = [];
        try
        {
            result = await aiManager.ProposeAsync(job, recipeManager.Recipes, stoppingToken);
            if (result.HasProposal)
            {
                saved = await mealPlanManager.FillEmptyDaysAsync([.. result.Dishes.Select(d => new PlannedRecipe(d.Date, d.Recipe, d.Title))], stoppingToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            // The proposal could not be saved (the database): the job ends with a problem, so the screens stop showing it as running.
            logger.LogError(ex, "Meal plan AI could not save the proposal for the week of {Week}", job.Week);
            result = (result ?? new AiPlanResult { Week = job.Week }) with { Problem = AiPlanProblem.Failed };
        }

        await aiManager.CompleteAsync(job, result, saved, stoppingToken);
    }
}
