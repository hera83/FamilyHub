using web.Infrastructure.Time;
using web.Managers.Glucose.Dtos;
using web.Managers.Glucose.Interfaces;
using web.Managers.Glucose.Rules;
using web.Repositories.GlucosePreferences.Interfaces;
using web.Services.Dexcom;
using web.Services.Dexcom.Interfaces;

namespace web.Managers.Glucose;

/// <inheritdoc cref="IGlucoseManager"/>
public sealed class GlucoseManager(
    IDexcomService dexcomService,
    IGlucosePreferenceRepository preferenceRepository,
    IHubClock clock,
    ILogger<GlucoseManager> logger) : IGlucoseManager
{
    /// <summary>Time in range can be shown for up to 90 days ("3 måneder").</summary>
    public const int HistoryDays = 90;

    /// <summary>Fetched every minute: new readings, and readings Dexcom delivers late after a short signal loss.</summary>
    internal static readonly TimeSpan RecentWindow = TimeSpan.FromHours(3);

    /// <summary>The last day is fetched again every half hour: Dexcom can fill gaps of several hours.</summary>
    internal static readonly TimeSpan DayWindow = TimeSpan.FromDays(1);

    internal static readonly TimeSpan DayRefreshInterval = TimeSpan.FromMinutes(30);

    /// <summary>The history is fetched in pieces, newest first, so the page fills before the old days arrive.</summary>
    internal static readonly TimeSpan HistoryChunk = TimeSpan.FromDays(30);

    /// <summary>A reading stamped a moment ahead of our clock is not missed.</summary>
    private static readonly TimeSpan AheadOfNow = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim refreshLock = new(1, 1);

    private GlucoseReading[] readings = [];
    private DateTimeOffset? lastDayRefresh;

    public event Action? Changed;

    public bool IsConfigured { get; private set; }

    public GlucoseSettings Settings { get; private set; } = new();

    public GlucoseSyncStatus Status { get; private set; } = GlucoseSyncStatus.Never;

    public GlucoseReading? Latest => readings is [.., var last] ? last : null;

    public bool HasData => Status.LastSuccess is not null;

    public IReadOnlyList<GlucoseReading> GetReadings(DateTimeOffset from, DateTimeOffset to) => GlucoseHistory.Slice(readings, from, to);

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IsConfigured = await dexcomService.IsConfiguredAsync(cancellationToken);
        Settings = (await preferenceRepository.GetAsync(cancellationToken))?.ToSettings() ?? new GlucoseSettings();
        NotifyChanged();
    }

    public async Task SaveSettingsAsync(GlucoseSettings settings, CancellationToken cancellationToken = default)
    {
        // Every screen shows the new value at once; a failed save reaches the caller (a toast on the settings page).
        Settings = settings.Normalized();
        NotifyChanged();
        await preferenceRepository.SaveAsync(Settings.ToPreferenceDto(), cancellationToken);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await refreshLock.WaitAsync(cancellationToken);
        try
        {
            var now = clock.Now;
            var configured = await dexcomService.IsConfiguredAsync(cancellationToken);
            if (configured != IsConfigured)
            {
                IsConfigured = configured;
                NotifyChanged();
            }

            if (!configured)
            {
                SetStatus(Status with { LastAttempt = now, Problem = GlucoseProblem.NotConfigured });
                return;
            }

            try
            {
                if (!Status.HistoryLoaded)
                {
                    await LoadHistoryAsync(now, cancellationToken);
                }
                else if (lastDayRefresh is not { } last || now - last >= DayRefreshInterval)
                {
                    await FetchAsync(now - DayWindow, now, now, cancellationToken);
                    lastDayRefresh = now;
                }
                else
                {
                    await FetchAsync(now - RecentWindow, now, now, cancellationToken);
                }

                SetStatus(Status with { LastAttempt = now, LastSuccess = now, Problem = GlucoseProblem.None, HistoryLoaded = true });
            }
            catch (DexcomException ex)
            {
                // Once per failed round. The exception never holds a reading; the API's own detail is English and only for the log.
                logger.Log(ex.Problem == DexcomProblem.Offline ? LogLevel.Information : LogLevel.Warning, ex,
                    "Could not fetch glucose readings ({Problem}, {StatusCode}): {Detail}", ex.Problem, (int?)ex.UpstreamStatusCode, ex.UpstreamDetail);
                SetStatus(Status with { LastAttempt = now, Problem = ToProblem(ex.Problem) });
            }
        }
        finally
        {
            refreshLock.Release();
        }
    }

    private async Task LoadHistoryAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The last day first, so the page has something to show at once.
        await FetchAsync(now - DayWindow, now, now, cancellationToken);
        SetStatus(Status with { LastSuccess = now, Problem = GlucoseProblem.None });

        var oldest = now - TimeSpan.FromDays(HistoryDays);
        for (var to = now - DayWindow; to > oldest; to -= HistoryChunk)
        {
            var from = to - HistoryChunk < oldest ? oldest : to - HistoryChunk;
            await FetchAsync(from, to, now, cancellationToken);
        }

        lastDayRefresh = now;
    }

    private async Task FetchAsync(DateTimeOffset from, DateTimeOffset to, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var until = to >= now ? now + AheadOfNow : to;
        var fetched = DexcomMapping.ToReadings(await dexcomService.GetReadingsAsync(from, until, cancellationToken));

        var merged = GlucoseHistory.Merge(readings, from, until, fetched, now - TimeSpan.FromDays(HistoryDays));
        if (!merged.AsSpan().SequenceEqual(readings))
        {
            readings = merged;
            NotifyChanged();
        }
    }

    private void SetStatus(GlucoseSyncStatus status)
    {
        var changed = status.Problem != Status.Problem || status.HistoryLoaded != Status.HistoryLoaded || (Status.LastSuccess is null) != (status.LastSuccess is null);
        Status = status;
        if (changed)
        {
            NotifyChanged();
        }
    }

    private void NotifyChanged()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A GlucoseManager.Changed handler failed");
        }
    }

    private static GlucoseProblem ToProblem(DexcomProblem problem) => problem switch
    {
        DexcomProblem.NotConfigured => GlucoseProblem.NotConfigured,
        DexcomProblem.Offline => GlucoseProblem.Offline,
        DexcomProblem.Unauthorized => GlucoseProblem.Unauthorized,
        _ => GlucoseProblem.Failed,
    };
}
