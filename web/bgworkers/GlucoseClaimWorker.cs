using web.Managers.GlucoseClaims.Interfaces;

namespace web.BgWorkers;

/// <summary>
/// Fills the claim form for the family's sensor claims, one at a time (<see cref="IGlucoseClaimManager.ProcessNextAsync"/>), so nobody
/// has to wait at the screen, and sends the ones the family has said yes to (»Reklamér« or »Send«). Waits until it is woken (a new, changed, retried,
/// restored or approved claim, or details for a claim that were saved) or a minute has passed, which is when a retry is due (the
/// project's deviation 7). Each round also deletes the files of claims removed a while ago
/// (<see cref="IGlucoseClaimManager.CleanUpAsync"/>). The manager is a singleton (deviation 4), and claims left half filled at a restart
/// are queued again by its <c>LoadAsync</c> (one left half sent is never sent again by itself).
/// </summary>
public class GlucoseClaimWorker(
    IGlucoseClaimManager claims,
    TimeProvider timeProvider,
    ILogger<GlucoseClaimWorker> logger) : BackgroundService
{
    /// <summary>The longest wait without being woken, so a retry that is due is noticed.</summary>
    public static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await claims.ProcessNextAsync(stoppingToken))
                {
                    // One claim at a time, until no claim is ready.
                }

                // The files of claims that were removed a while ago (kept for "Fortryd").
                await claims.CleanUpAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Never let the worker die – the next round may well succeed. The claim stays in the queue (or half filled until a restart).
                logger.LogError(ex, "{Worker} failed", nameof(GlucoseClaimWorker));
            }

            try
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                await Task.WhenAny(Task.Delay(MaxWait, timeProvider, wait.Token), claims.WaitForClaimsAsync(wait.Token));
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
