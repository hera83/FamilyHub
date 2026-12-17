using web.Managers.Recipes.Dtos;
using web.Managers.ShoppingLists.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Keeps the shopping list's staples in step with Mambeno's ingredient list: fetches at once at start-up, then every
/// <c>Mambeno:WorkerIntervalSeconds</c> (standard 900), and five minutes after a failure. Not set up = no call; it is checked again on
/// the interval, in case the key has been added. Screens never wait for it: they use the copy and get <c>Changed</c>.
/// The manager is a singleton (the project's deviation 4), so no scope is needed.
/// </summary>
public class IngredientSyncWorker(
    IShoppingListManager shoppingListManager,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<IngredientSyncWorker> logger) : BackgroundService
{
    public const int DefaultIntervalSeconds = 900;

    public static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(5);

    /// <summary>The interval from configuration – the standard when it is missing or not a positive number.</summary>
    public static TimeSpan IntervalFrom(IConfiguration configuration) =>
        TimeSpan.FromSeconds(int.TryParse(configuration["Mambeno:WorkerIntervalSeconds"], out var seconds) && seconds > 0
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
                    ok = await shoppingListManager.RefreshStaplesAsync(stoppingToken)
                        || shoppingListManager.StapleStatus.Problem == MambenoProblem.NotConfigured;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Expected at shutdown.
                }
                catch (Exception ex)
                {
                    // Never let the worker die – the next round may well succeed. The copy is kept and the status shown on the screen.
                    logger.LogError(ex, "{Worker} failed", nameof(IngredientSyncWorker));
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
