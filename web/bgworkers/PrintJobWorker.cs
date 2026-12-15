using Microsoft.Extensions.Logging;
using web.Managers.PrintJobs;
using web.Managers.PrintJobs.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Follows the jobs sent from Family Hub until the print server reports them done, so <see cref="IPrintJobManager.JobChanged"/>
/// fires on every screen. Sleeps while nothing is being printed – no calls to the print server then.
/// </summary>
internal sealed class PrintJobWorker(IPrintJobManager printing, TimeProvider time, ILogger<PrintJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!printing.HasActiveJobs)
                {
                    await printing.WaitForJobsAsync(stoppingToken);
                }

                await Task.Delay(PrintJobManager.PollInterval, time, stoppingToken);
                await printing.RefreshActiveJobsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Never let the worker die – the next round may well succeed.
                logger.LogError(ex, "Following print jobs failed");
            }
        }
    }
}
