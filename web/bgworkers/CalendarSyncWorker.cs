using web.Managers.Calendars.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Keeps the calendar fresh: syncs at start-up, every <c>Calendar:WorkerIntervalSeconds</c> (default 5 minutes) and whenever something
/// asks for it. Uses the manager's own wait instead of a PeriodicTimer, so it can be woken (the project's deviation 7).
/// </summary>
internal sealed class CalendarSyncWorker(ICalendarManager calendar, ILogger<CalendarSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await calendar.SyncAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Never let the worker die: the next round may well succeed. The status is shown on the screen.
                logger.LogError(ex, "{Worker} failed", nameof(CalendarSyncWorker));
            }

            try
            {
                await calendar.WaitForNextSyncAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
