using web.Managers.SchoolCalendars.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Looks for school calendar links that are due every <c>SchoolCalendar:WorkerIntervalSeconds</c> (standard 300) – at once at
/// startup, then on the interval. Each link is fetched every 30 minutes, 10 minutes after a failure (SchoolCalendarManager).
/// The manager is a singleton (the project's deviation 4), so no scope is needed.
/// </summary>
public class SchoolCalendarSyncWorker(
    ISchoolCalendarManager schoolCalendarManager,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<SchoolCalendarSyncWorker> logger) : BackgroundService
{
    public const int DefaultIntervalSeconds = 300;

    /// <summary>The interval from configuration – the standard when it is missing or not a positive number.</summary>
    public static TimeSpan IntervalFrom(IConfiguration configuration) =>
        TimeSpan.FromSeconds(int.TryParse(configuration["SchoolCalendar:WorkerIntervalSeconds"], out var seconds) && seconds > 0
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
                    await schoolCalendarManager.RefreshDueAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Expected at shutdown.
                }
                catch (Exception ex)
                {
                    // Never let the worker die – the next round may well succeed. The status is shown on the screen.
                    logger.LogError(ex, "{Worker} failed", nameof(SchoolCalendarSyncWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync throws when stoppingToken is cancelled.
        }
    }
}
