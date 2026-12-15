using web.Managers.Glucose.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Fetches new glucose readings at once at start-up, then every <c>Dexcom:WorkerIntervalSeconds</c> (standard 60). Dexcom measures every
/// 5 minutes, so a new reading shows within a minute. Failures are kept in the manager's status and shown on the screen.
/// The manager is a singleton (the project's deviation 4), so no scope is needed.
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
        using var timer = new PeriodicTimer(IntervalFrom(configuration), timeProvider);
        try
        {
            do
            {
                try
                {
                    await glucoseManager.RefreshAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Expected at shutdown.
                }
                catch (Exception ex)
                {
                    // Never let the worker die – the next round may well succeed. The status is shown on the screen.
                    logger.LogError(ex, "{Worker} failed", nameof(GlucoseSyncWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync throws when stoppingToken is cancelled.
        }
    }
}
