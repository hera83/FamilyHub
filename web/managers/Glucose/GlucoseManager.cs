using web.Infrastructure.Time;
using web.Managers.Glucose.Dtos;
using web.Managers.Glucose.Interfaces;
using web.Managers.Glucose.Rules;
using web.Repositories.GlucosePreferences.Interfaces;
using web.Services.Dexcom;
using web.Services.Dexcom.Dtos.Family;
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

    /// <summary>How often the last day is fetched again and the family's members are looked up again.</summary>
    internal static readonly TimeSpan DayRefreshInterval = TimeSpan.FromMinutes(30);

    /// <summary>The history is fetched in pieces, newest first, so the page fills before the old days arrive.</summary>
    internal static readonly TimeSpan HistoryChunk = TimeSpan.FromDays(30);

    /// <summary>A reading stamped a moment ahead of our clock is not missed.</summary>
    private static readonly TimeSpan AheadOfNow = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim refreshLock = new(1, 1);

    private GlucoseReading[] readings = [];
    private DateTimeOffset? lastDayRefresh;

    // The member whose readings are in memory, and when the members were last looked up (with which Dexcom:MemberName).
    private Guid? memberId;
    private bool memberPassive;
    private DateTimeOffset? lastMemberLookup;
    private string? lookedUpName;

    public event Action? Changed;

    public bool IsConfigured { get; private set; }

    public string? MemberName { get; private set; }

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
                // A new key may belong to another family: the members are looked up again when it comes.
                lastMemberLookup = null;
                SetStatus(Status with { LastAttempt = now, Problem = GlucoseProblem.NotConfigured });
                return;
            }

            try
            {
                if (await GetMemberAsync(now, force: false, cancellationToken) is not { } id)
                {
                    return;
                }

                try
                {
                    await FetchRoundAsync(id, now, cancellationToken);
                }
                catch (DexcomException ex) when (ex.Problem == DexcomProblem.NotFound)
                {
                    // The member is gone (deleted, or created again with a new id): look it up again at once.
                    if (await GetMemberAsync(now, force: true, cancellationToken) is not { } newId)
                    {
                        return;
                    }

                    await FetchRoundAsync(newId, now, cancellationToken);
                }

                SetStatus(Status with { LastAttempt = now, LastSuccess = now, Problem = MemberProblem, HistoryLoaded = true });
            }
            catch (DexcomException ex)
            {
                // Once per failed round. The exception never holds a reading; the API's own detail is only for the log.
                if (ex.Problem != DexcomProblem.NotConfigured)
                {
                    logger.Log(ex.Problem == DexcomProblem.Offline ? LogLevel.Information : LogLevel.Warning, ex,
                        "Could not fetch glucose readings ({Problem}, {StatusCode}): {Detail}", ex.Problem, (int?)ex.UpstreamStatusCode, ex.UpstreamDetail);
                }

                SetStatus(Status with { LastAttempt = now, Problem = ToProblem(ex.Problem) });
            }
        }
        finally
        {
            refreshLock.Release();
        }
    }

    /// <summary>A passive member's stored readings are shown, but the family is told that no new ones arrive.</summary>
    private GlucoseProblem MemberProblem => memberPassive ? GlucoseProblem.LoginRejected : GlucoseProblem.None;

    /// <summary>
    /// The member to fetch readings for. The members are looked up the first time, every half hour, when Dexcom:MemberName changes,
    /// and while no member can be chosen. Null when none can be chosen (the reason is in <see cref="Status"/>).
    /// </summary>
    private async Task<Guid?> GetMemberAsync(DateTimeOffset now, bool force, CancellationToken cancellationToken)
    {
        var name = await dexcomService.GetConfiguredMemberNameAsync(cancellationToken);
        var due = force
            || memberId is null
            || !string.Equals(name, lookedUpName, StringComparison.Ordinal)
            || lastMemberLookup is not { } last
            || now - last >= DayRefreshInterval;
        if (!due)
        {
            return memberId;
        }

        var members = await dexcomService.GetAllFamilyAsync(cancellationToken);
        var (member, problem) = DexcomMapping.ChooseMember(members, name);
        lastMemberLookup = now;
        lookedUpName = name;

        if (member?.Id != memberId)
        {
            SwitchMember(member);
        }

        if (member is null)
        {
            if (problem != Status.Problem)
            {
                // No names: they are personal data. The number tells enough together with the manual.
                logger.LogWarning("No glucose family member to show ({Problem}, {MemberCount} members)", problem, members.Count);
            }

            SetStatus(Status with { LastAttempt = now, Problem = problem });
            return null;
        }

        var passive = DexcomMapping.IsPassive(member);
        if (passive && !memberPassive)
        {
            logger.LogWarning("Dexcom refuses the glucose family member's login ({StatusReason}): no new readings arrive", member.StatusReason);
        }

        memberPassive = passive;
        if (member.Name != MemberName)
        {
            MemberName = member.Name;
            NotifyChanged();
        }

        return member.Id;
    }

    /// <summary>Another member (or none): the readings in memory belong to the previous one and are dropped.</summary>
    private void SwitchMember(GetAllFamilyResponseDto? member)
    {
        var hadMember = memberId is not null;
        memberId = member?.Id;
        MemberName = member?.Name;
        memberPassive = false;
        lastDayRefresh = null;
        if (hadMember)
        {
            readings = [];
            Status = GlucoseSyncStatus.Never with { LastAttempt = Status.LastAttempt, Problem = Status.Problem };
        }

        NotifyChanged();
    }

    private async Task FetchRoundAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!Status.HistoryLoaded)
        {
            await LoadHistoryAsync(id, now, cancellationToken);
        }
        else if (lastDayRefresh is not { } last || now - last >= DayRefreshInterval)
        {
            await FetchAsync(id, now - DayWindow, now, now, cancellationToken);
            lastDayRefresh = now;
        }
        else
        {
            await FetchAsync(id, now - RecentWindow, now, now, cancellationToken);
        }
    }

    private async Task LoadHistoryAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The last day first, so the page has something to show at once.
        await FetchAsync(id, now - DayWindow, now, now, cancellationToken);
        SetStatus(Status with { LastSuccess = now, Problem = MemberProblem });

        var oldest = now - TimeSpan.FromDays(HistoryDays);
        for (var to = now - DayWindow; to > oldest; to -= HistoryChunk)
        {
            var from = to - HistoryChunk < oldest ? oldest : to - HistoryChunk;
            await FetchAsync(id, from, to, now, cancellationToken);
        }

        lastDayRefresh = now;
    }

    private async Task FetchAsync(Guid id, DateTimeOffset from, DateTimeOffset to, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var until = to >= now ? now + AheadOfNow : to;
        var request = new GetValuesFamilyRequestDto { FromUtc = from, ToUtc = until };
        var fetched = DexcomMapping.ToReadings(await dexcomService.GetValuesFamilyAsync(id, request, cancellationToken));

        // The API's period is from and including, up to but not including: Merge keeps the readings on the edges.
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
