using web.Components.Ui;
using web.Infrastructure.Time;
using web.Managers.GlucoseClaims.Dtos;
using web.Managers.GlucoseClaims.Interfaces;
using web.Managers.GlucoseClaims.Rules;
using web.Managers.GlucoseDevices.Rules;
using web.Repositories.GlucoseClaims.Dtos;

namespace web.Components.Dexcom;

/// <summary>
/// Tells the screen that pressed "Reklamér" how the claim went (step 93). The screen goes straight on to the new sensor, and the
/// background job fills and sends the claim meanwhile, so the outcome comes as a toast wherever the screen is by then: sent (or tested, outside
/// production), perhaps sent, or not sent and why. What makes it wait – a retry, or the member's details – is told once, and it is
/// followed until it is done. One per screen (scoped), so it outlives the page. After a reload the claim is still under
/// "Reklamationer" on Dexcom-indstillinger. Personal data: the toasts only name what went wrong.
/// </summary>
internal sealed class SensorClaimToasts : IDisposable
{
    private const string WhereItIs = "Den står under Reklamationer på Dexcom-indstillinger.";

    // The claims made on this screen that are not done yet, with what was last told about why they wait.
    private readonly Dictionary<Guid, SensorClaimProgress?> followed = [];
    private readonly IGlucoseClaimManager claims;
    private readonly IHubClock clock;
    private readonly IToastService toasts;

    public SensorClaimToasts(IGlucoseClaimManager claims, IHubClock clock, IToastService toasts)
    {
        this.claims = claims;
        this.clock = clock;
        this.toasts = toasts;
        claims.Changed += Check;
    }

    /// <summary>Follows a claim this screen just made. The job may be done with it already.</summary>
    public void Follow(Guid claimId)
    {
        lock (followed)
        {
            followed[claimId] = null;
        }

        Check();
    }

    public void Dispose() => claims.Changed -= Check;

    // From any thread. What to tell is decided under the lock, so each outcome is told once, and shown outside it.
    private void Check()
    {
        List<Action> news = [];
        lock (followed)
        {
            foreach (var (id, told) in followed.ToList())
            {
                if (claims.GetClaim(id) is not { } claim)
                {
                    // Removed: nothing is sent, and the family did it themselves.
                    followed.Remove(id);
                    continue;
                }

                var progress = claim.Progress(claims.IsProfileReady(claim.MemberId), clock.Now);
                if (!claim.State.WillBeSent())
                {
                    followed.Remove(id);
                    news.Add(() => TellOutcome(claim, progress));
                }
                else if (progress is SensorClaimProgress.Retrying or SensorClaimProgress.WaitingForDetails && progress != told)
                {
                    followed[id] = progress;
                    news.Add(() => TellWaiting(claim, progress));
                }
            }
        }

        foreach (var tell in news)
        {
            tell();
        }
    }

    private void TellOutcome(GlucoseClaimDto claim, SensorClaimProgress progress)
    {
        switch (progress)
        {
            case SensorClaimProgress.Sent:
                toasts.Success("Reklamationen er sendt", "Rubin Medical har fået den.");
                break;
            case SensorClaimProgress.Tested:
                toasts.Success("Reklamationen er testet, ikke sendt", "Rubin Medical har ikke fået den.");
                break;
            case SensorClaimProgress.SendUnconfirmed:
                toasts.Error("Reklamationen er måske sendt", $"Se efter en mail fra Rubin Medical, eller ring på 70 27 52 20. {WhereItIs}");
                break;
            default:
                toasts.Error("Reklamationen blev ikke sendt", claim.State.ProblemText() is { } problem ? $"{problem} {WhereItIs}" : WhereItIs);
                break;
        }
    }

    private void TellWaiting(GlucoseClaimDto claim, SensorClaimProgress progress)
    {
        if (progress == SensorClaimProgress.WaitingForDetails)
        {
            toasts.Warning("Reklamationen venter på oplysninger", "Udfyld dem på Dexcom-indstillinger, så sendes den af sig selv.");
        }
        else
        {
            toasts.Warning("Reklamationen er ikke sendt endnu",
                $"{claim.State.ProblemText()} Family Hub prøver igen {GlucoseDeviceRules.When(claim.State.NextAttemptAt!.Value, clock.Now, clock.TimeZone)}.");
        }
    }
}
