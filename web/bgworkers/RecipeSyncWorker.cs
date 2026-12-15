using web.Managers.Recipes.Interfaces;
using web.Services.RecipeBook;

namespace web.BgWorkers;

/// <summary>
/// Keeps the local copy of the recipe book fresh: fetches at once at start-up, then every <c>RecipeBook:WorkerIntervalSeconds</c>
/// (standard 900), and two minutes after a failure. Screens never wait for it: they show the copy and get <c>Changed</c>.
/// The manager is a singleton (the project's deviation 4), so no scope is needed.
/// </summary>
public class RecipeSyncWorker(
    IRecipeManager recipeManager,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<RecipeSyncWorker> logger) : BackgroundService
{
    public const int DefaultIntervalSeconds = 900;

    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(2);

    /// <summary>The interval from configuration – the standard when it is missing or not a positive number.</summary>
    public static TimeSpan IntervalFrom(IConfiguration configuration) =>
        TimeSpan.FromSeconds(int.TryParse(configuration["RecipeBook:WorkerIntervalSeconds"], out var seconds) && seconds > 0
            ? seconds
            : DefaultIntervalSeconds);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = IntervalFrom(configuration);
        using var timer = new PeriodicTimer(interval, timeProvider);
        try
        {
            do
            {
                var ok = false;
                try
                {
                    // Not set up = nothing to fetch. It is checked again on the interval, in case the key has been added.
                    ok = await recipeManager.RefreshAsync(stoppingToken) || recipeManager.Status.Problem == RecipeBookProblem.NotConfigured;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Expected at shutdown.
                }
                catch (Exception ex)
                {
                    // Never let the worker die – the next round may well succeed. The status is shown on the screen.
                    logger.LogError(ex, "{Worker} failed", nameof(RecipeSyncWorker));
                }

                timer.Period = ok ? interval : RetryAfterFailure;
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync throws when stoppingToken is cancelled.
        }
    }
}
