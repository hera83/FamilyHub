using web.Managers.Glucose.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Fetches new glucose readings at once at start-up, then <c>Dexcom:WorkerIntervalSeconds</c> (standard 60) after each round, or at
/// once when the manager asks for it (a family member switched on). Dexcom measures every 5 minutes, so a new reading shows within a
/// minute. Uses its own wait instead of a PeriodicTimer, so it can be woken (the project's deviation 7). Failures are kept in the
/// manager's status and shown on the screen. The manager is a singleton (the project's deviation 4), so no scope is needed.
/// </summary>
public class GlucoseSyncWorker(
    IGlucoseManager glucoseManager,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<GlucoseSyncWorker> logger) : BackgroundService
{
    public const int DefaultIntervalSeconds = 60;

    /// <summary>The interval from configuration – the standard when it is missing or not a positive number.</summary>
    public static TimeSpan IntervalFrom(IConfiguration configuration) =>
        TimeSpan.FromSeconds(int.TryParse(configuration["Dexcom:WorkerIntervalSeconds"], out var seconds) && seconds > 0
            ? seconds
            : DefaultIntervalSeconds);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = IntervalFrom(configuration);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await glucoseManager.RefreshAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Never let the worker die – the next round may well succeed. The status is shown on the screen.
                logger.LogError(ex, "{Worker} failed", nameof(GlucoseSyncWorker));
            }

            try
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                await Task.WhenAny(Task.Delay(interval, timeProvider, wait.Token), glucoseManager.WaitForRefreshRequestAsync(wait.Token));
                await wait.CancelAsync();
                stoppingToken.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
