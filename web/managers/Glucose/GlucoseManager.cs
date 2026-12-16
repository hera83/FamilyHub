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
    ILogger<GlucoseManager> logger) : IGlucoseManager, IDisposable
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

    /// <summary>How often each member's followers are fetched again: they seldom change, and every call goes on to Dexcom.</summary>
    internal static readonly TimeSpan FollowersInterval = TimeSpan.FromMinutes(30);

    /// <summary>The followers are tried again this long after a failure, and the Dexcom page never asks for them more often.</summary>
    internal static readonly TimeSpan FollowersRetryInterval = TimeSpan.FromMinutes(5);

    /// <summary>A reading stamped a moment ahead of our clock is not missed.</summary>
    private static readonly TimeSpan AheadOfNow = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim refreshLock = new(1, 1);
    private readonly SemaphoreSlim refreshRequested = new(0, 1);

    // One entry per member shown. Replaced, never changed in place, so the screens can read while a round runs.
    // Only changed under refreshLock.
    private IReadOnlyDictionary<Guid, MemberState> states = new Dictionary<Guid, MemberState>();

    private DateTimeOffset? lastMemberLookup;
    private volatile bool memberLookupRequested;
    private volatile bool followersRequested;

    public event Action? Changed;

    public bool IsConfigured { get; private set; }

    public GlucoseSettings Settings { get; private set; } = new();

    public GlucoseSyncStatus Status { get; private set; } = GlucoseSyncStatus.Never;

    public IReadOnlyList<GlucoseMember> Members { get; private set; } = [];

    public IReadOnlyList<GlucoseMember> ShownMembers => Settings.ShownOf(Members);

    public GlucoseSyncStatus GetStatus(Guid memberId) => states.GetValueOrDefault(memberId)?.Status ?? GlucoseSyncStatus.Never;

    public GlucoseReading? GetLatest(Guid memberId) => states.GetValueOrDefault(memberId)?.Readings is [.., var last] ? last : null;

    public IReadOnlyList<GlucoseReading> GetReadings(Guid memberId, DateTimeOffset from, DateTimeOffset to) =>
        states.TryGetValue(memberId, out var state) ? GlucoseHistory.Slice(state.Readings, from, to) : [];

    public IReadOnlyList<GlucoseFollower>? GetFollowers(Guid memberId) => states.GetValueOrDefault(memberId)?.Followers;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IsConfigured = await dexcomService.IsConfiguredAsync(cancellationToken);
        Settings = (await preferenceRepository.GetAsync(cancellationToken))?.ToSettings() ?? new GlucoseSettings();
        NotifyChanged();
    }

    public async Task SaveSettingsAsync(GlucoseSettings settings, CancellationToken cancellationToken = default)
    {
        // Every screen shows the new value at once; a failed save reaches the caller (a toast on the settings page).
        var shownBefore = ShownMembers.Select(m => m.Id).ToHashSet();
        Settings = settings.Normalized();
        NotifyChanged();

        // A member switched on is fetched at once; a member switched off has its readings dropped by that round.
        if (!shownBefore.SetEquals(ShownMembers.Select(m => m.Id)))
        {
            RequestRefresh();
        }

        await preferenceRepository.SaveAsync(Settings.ToPreferenceDto(), cancellationToken);
    }

    public Task SetShownAsync(Guid memberId, bool shown, CancellationToken cancellationToken = default)
    {
        // The first choice turns "every member" into a list. Members no longer in the API are forgotten.
        var known = Members;
        var ids = (Settings.ShownMemberIds ?? [.. known.Select(m => m.Id)])
            .Where(id => id != memberId && (known.Count == 0 || known.Any(m => m.Id == id)))
            .ToList();
        if (shown)
        {
            ids.Add(memberId);
        }

        return SaveSettingsAsync(Settings with { ShownMemberIds = ids }, cancellationToken);
    }

    public async Task<AddedGlucoseMember> AddMemberAsync(GlucoseMemberDraft draft, CancellationToken cancellationToken = default)
    {
        if (GlucoseMemberRules.Cleaned(draft) is not { } cleaned)
        {
            return new AddedGlucoseMember { Result = AddGlucoseMemberResult.Invalid };
        }

        if (GlucoseMemberRules.IsNameTaken(cleaned.Name, Members))
        {
            return new AddedGlucoseMember { Result = AddGlucoseMemberResult.NameTaken };
        }

        CreateFamilyResponseDto created;
        try
        {
            // Outside the lock: the API logs in at Dexcom first, and the rounds should not wait for that.
            var request = new CreateFamilyRequestDto { Name = cleaned.Name, AccountName = cleaned.AccountName, Password = cleaned.Password };
            created = await dexcomService.CreateFamilyAsync(request, cancellationToken);
        }
        catch (DexcomException ex) when (ex.Problem is DexcomProblem.Conflict or DexcomProblem.Invalid)
        {
            // Never the name, the user name or the password: only what went wrong.
            logger.LogInformation("A glucose family member was not added ({Problem}, {StatusCode}): {Detail}",
                ex.Problem, (int?)ex.UpstreamStatusCode, ex.UpstreamDetail);
            return new AddedGlucoseMember
            {
                Result = ex.Problem == DexcomProblem.Conflict ? AddGlucoseMemberResult.NameTaken : AddGlucoseMemberResult.LoginRejected,
            };
        }

        var member = DexcomMapping.ToMember(created);
        await refreshLock.WaitAsync(cancellationToken);
        try
        {
            Members = DexcomMapping.WithMember(Members, member);
            NotifyChanged();
        }
        finally
        {
            refreshLock.Release();
        }

        logger.LogInformation("A glucose family member was added ({ImportedReadings} readings from the last day)", created.ImportedReadings);

        // Switched on, also when the family has chosen members: a member just added should not be hidden. SaveSettingsAsync
        // asks for a round when the members shown change; the lookup makes the whole list match the API again.
        if (Settings.ShownMemberIds is { } ids && !ids.Contains(member.Id))
        {
            await SaveSettingsAsync(Settings with { ShownMemberIds = [.. ids, member.Id] }, cancellationToken);
        }

        RequestRefresh(lookUpMembers: true);
        return new AddedGlucoseMember { Result = AddGlucoseMemberResult.Added, Member = member, ImportedReadings = created.ImportedReadings };
    }

    public async Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default)
    {
        try
        {
            await dexcomService.DeleteFamilyAsync(memberId, cancellationToken);
        }
        catch (DexcomException ex) when (ex.Problem == DexcomProblem.NotFound)
        {
            // Already gone in the API (deleted elsewhere): it only has to leave the screens.
        }

        await refreshLock.WaitAsync(cancellationToken);
        try
        {
            // The member and its readings (health data) leave memory at once.
            Members = [.. Members.Where(m => m.Id != memberId)];
            states = states.Where(s => s.Key != memberId).ToDictionary();
            NotifyChanged();
        }
        finally
        {
            refreshLock.Release();
        }

        logger.LogInformation("A glucose family member was removed");
        if (Settings.ShownMemberIds is { } ids && ids.Contains(memberId))
        {
            await SaveSettingsAsync(Settings with { ShownMemberIds = [.. ids.Where(id => id != memberId)] }, cancellationToken);
        }

        RequestRefresh(lookUpMembers: true);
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
                await RoundAsync(now, cancellationToken);
            }
            catch (DexcomException ex)
            {
                // Once per failed round. The exception never holds a reading; the API's own detail is only for the log.
                if (ex.Problem != DexcomProblem.NotConfigured)
                {
                    logger.Log(ex.Problem == DexcomProblem.Offline ? LogLevel.Information : LogLevel.Warning, ex,
                        "Could not fetch glucose readings ({Problem}, {StatusCode}): {Detail}", ex.Problem, (int?)ex.UpstreamStatusCode, ex.UpstreamDetail);
                }

                // It hit every member: each tab shows it too.
                var problem = ToProblem(ex.Problem);
                SetStatus(Status with { LastAttempt = now, Problem = problem });
                foreach (var state in states.Values)
                {
                    SetMemberStatus(state, state.Status with { LastAttempt = now, Problem = problem });
                }
            }
        }
        finally
        {
            refreshLock.Release();
        }
    }

    public void RequestRefresh(bool lookUpMembers = false)
    {
        if (lookUpMembers)
        {
            memberLookupRequested = true;
        }

        try
        {
            if (refreshRequested.CurrentCount == 0)
            {
                refreshRequested.Release();
            }
        }
        catch (SemaphoreFullException)
        {
            // Already asked for.
        }
    }

    public Task WaitForRefreshRequestAsync(CancellationToken cancellationToken) => refreshRequested.WaitAsync(cancellationToken);

    public void RequestFollowers()
    {
        // Only when a list is older than the retry interval: opening the page again and again does not call Dexcom again and again.
        var now = clock.Now;
        var current = states;
        if (ShownMembers.Any(m => current.GetValueOrDefault(m.Id)?.FollowersAttempt is { } last && now - last >= FollowersRetryInterval))
        {
            followersRequested = true;
            RequestRefresh();
        }
    }

    /// <summary>
    /// The members if a lookup is due, then every member shown. Offline, the key refused and a missing configuration hit every
    /// member and are thrown; anything else only fails that member, and the others are fetched.
    /// </summary>
    private async Task RoundAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (memberLookupRequested || lastMemberLookup is not { } last || now - last >= DayRefreshInterval)
        {
            await LookUpMembersAsync(now, cancellationToken);
        }

        DropHiddenMembers();
        if (Members.Count == 0)
        {
            return;
        }

        var shown = ShownMembers;
        var (failures, gone) = await FetchMembersAsync(shown, now, cancellationToken);
        if (gone)
        {
            // NotFound: a member was deleted in the API, or created again with a new id. The members are looked up again, a member
            // that is gone is not counted as a failure, and a member that is new and shown (e.g. created again) is fetched at once.
            await LookUpMembersAsync(now, cancellationToken);
            DropHiddenMembers();
            if (Members.Count == 0)
            {
                return;
            }

            var stillShown = ShownMembers;
            failures.RemoveAll(f => stillShown.All(m => m.Id != f.MemberId));
            var added = stillShown.Where(m => shown.All(s => s.Id != m.Id)).ToList();
            failures.AddRange((await FetchMembersAsync(added, now, cancellationToken)).Failures);
            shown = stillShown;
        }

        if (failures is [var (_, first), ..])
        {
            // Once per round, without names: they are personal data. The number tells enough together with the manual.
            logger.LogWarning(first, "Could not fetch glucose readings for {Failed} of {Shown} family members ({Problem}, {StatusCode}): {Detail}",
                failures.Count, shown.Count, first.Problem, (int?)first.UpstreamStatusCode, first.UpstreamDetail);
        }

        var allFailed = shown.Count > 0 && failures.Count == shown.Count;
        SetStatus(Status with
        {
            LastAttempt = now,
            LastSuccess = allFailed ? Status.LastSuccess : now,
            Problem = allFailed ? GlucoseProblem.Failed : GlucoseProblem.None,
        });

        // The followers of the members fetched this round. A member whose login Dexcom refuses keeps its last list: the API
        // cannot reach its Dexcom account either.
        var requested = followersRequested;
        followersRequested = false;
        var fetched = shown.Where(m => !m.LoginRejected && failures.All(f => f.MemberId != m.Id)).ToList();
        await FetchFollowersAsync(fetched, now, requested, cancellationToken);
    }

    /// <summary>
    /// The followers of each member whose list is due: the first time, every half hour, when the Dexcom page asked for it, and
    /// five minutes after a failure. A failure keeps the last list and never stops the readings; it is logged once a round,
    /// without names. The list is only kept in memory.
    /// </summary>
    private async Task FetchFollowersAsync(IReadOnlyList<GlucoseMember> members, DateTimeOffset now, bool requested, CancellationToken cancellationToken)
    {
        var due = 0;
        var failures = new List<DexcomException>();
        foreach (var member in members)
        {
            if (!states.TryGetValue(member.Id, out var state) || !FollowersDue(state, now, requested))
            {
                continue;
            }

            due++;
            state.FollowersAttempt = now;
            try
            {
                var followers = DexcomMapping.ToFollowers(await dexcomService.GetFollowersFollowAsync(member.Id, cancellationToken), now);
                state.FollowersDue = now + FollowersInterval;
                if (state.Followers is not { } before || !before.SequenceEqual(followers))
                {
                    state.Followers = followers;
                    NotifyChanged();
                }
            }
            catch (DexcomException ex)
            {
                state.FollowersDue = now + FollowersRetryInterval;
                failures.Add(ex);
            }
        }

        if (failures is [var first, ..])
        {
            logger.Log(first.Problem == DexcomProblem.Offline ? LogLevel.Information : LogLevel.Warning, first,
                "Could not fetch the Dexcom followers of {Failed} of {Due} glucose family members ({Problem}, {StatusCode}): {Detail}",
                failures.Count, due, first.Problem, (int?)first.UpstreamStatusCode, first.UpstreamDetail);
        }
    }

    private static bool FollowersDue(MemberState state, DateTimeOffset now, bool requested) =>
        state.FollowersDue is not { } dueAt
        || now >= dueAt
        || (requested && state.FollowersAttempt is { } last && now - last >= FollowersRetryInterval);

    /// <summary>
    /// Fetches each member in turn. Offline, the key refused and a missing configuration are thrown (they hit every member); any
    /// other failure only fails that member. <c>Gone</c> is true when the API no longer knows a member (NotFound).
    /// </summary>
    private async Task<(List<(Guid MemberId, DexcomException Error)> Failures, bool Gone)> FetchMembersAsync(
        IReadOnlyList<GlucoseMember> members, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var failures = new List<(Guid, DexcomException)>();
        var gone = false;
        foreach (var member in members)
        {
            var state = StateFor(member);
            try
            {
                await FetchRoundAsync(state, member, now, cancellationToken);
                SetMemberStatus(state, state.Status with { LastAttempt = now, LastSuccess = now, Problem = MemberProblem(member), HistoryLoaded = true });
            }
            catch (DexcomException ex) when (ex.Problem is not (DexcomProblem.Offline or DexcomProblem.Unauthorized or DexcomProblem.NotConfigured))
            {
                gone |= ex.Problem == DexcomProblem.NotFound;
                failures.Add((member.Id, ex));
                SetMemberStatus(state, state.Status with { LastAttempt = now, Problem = GlucoseProblem.Failed });
            }
        }

        return (failures, gone);
    }

    /// <summary>The family's members from the API, sorted by name. A member whose login Dexcom refuses is logged once.</summary>
    private async Task LookUpMembersAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var members = DexcomMapping.ToMembers(await dexcomService.GetAllFamilyAsync(cancellationToken));
        lastMemberLookup = now;
        memberLookupRequested = false;

        var newlyRejected = members.Count(m => m.LoginRejected && Members.FirstOrDefault(old => old.Id == m.Id)?.LoginRejected != true);
        if (newlyRejected > 0)
        {
            logger.LogWarning("Dexcom refuses the login of {Count} glucose family members: no new readings arrive for them", newlyRejected);
        }

        if (!members.SequenceEqual(Members))
        {
            Members = members;
            NotifyChanged();
        }

        if (members.Count == 0)
        {
            if (Status.Problem != GlucoseProblem.NoMembers)
            {
                logger.LogWarning("No glucose family members in the API ({Problem})", GlucoseProblem.NoMembers);
            }

            SetStatus(Status with { LastAttempt = now, Problem = GlucoseProblem.NoMembers });
        }
    }

    /// <summary>A member switched off, or gone from the API: its readings (health data) leave memory.</summary>
    private void DropHiddenMembers()
    {
        var shown = ShownMembers.Select(m => m.Id).ToHashSet();
        if (states.Keys.All(shown.Contains))
        {
            return;
        }

        states = states.Where(s => shown.Contains(s.Key)).ToDictionary();
        NotifyChanged();
    }

    private MemberState StateFor(GlucoseMember member)
    {
        if (states.TryGetValue(member.Id, out var state))
        {
            return state;
        }

        state = new MemberState();
        states = new Dictionary<Guid, MemberState>(states) { [member.Id] = state };
        return state;
    }

    /// <summary>A member whose login Dexcom refuses: the stored readings are shown, but the family is told that no new ones arrive.</summary>
    private static GlucoseProblem MemberProblem(GlucoseMember member) =>
        member.LoginRejected ? GlucoseProblem.LoginRejected : GlucoseProblem.None;

    private async Task FetchRoundAsync(MemberState state, GlucoseMember member, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!state.Status.HistoryLoaded)
        {
            await LoadHistoryAsync(state, member, now, cancellationToken);
        }
        else if (state.LastDayRefresh is not { } last || now - last >= DayRefreshInterval)
        {
            await FetchAsync(state, member.Id, now - DayWindow, now, now, cancellationToken);
            state.LastDayRefresh = now;
        }
        else
        {
            await FetchAsync(state, member.Id, now - RecentWindow, now, now, cancellationToken);
        }
    }

    private async Task LoadHistoryAsync(MemberState state, GlucoseMember member, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The last day first, so the page has something to show at once.
        await FetchAsync(state, member.Id, now - DayWindow, now, now, cancellationToken);
        SetMemberStatus(state, state.Status with { LastSuccess = now, Problem = MemberProblem(member) });

        var oldest = now - TimeSpan.FromDays(HistoryDays);
        for (var to = now - DayWindow; to > oldest; to -= HistoryChunk)
        {
            var from = to - HistoryChunk < oldest ? oldest : to - HistoryChunk;
            await FetchAsync(state, member.Id, from, to, now, cancellationToken);
        }

        state.LastDayRefresh = now;
    }

    private async Task FetchAsync(MemberState state, Guid id, DateTimeOffset from, DateTimeOffset to, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var until = to >= now ? now + AheadOfNow : to;
        var request = new GetValuesFamilyRequestDto { FromUtc = from, ToUtc = until };
        var fetched = DexcomMapping.ToReadings(await dexcomService.GetValuesFamilyAsync(id, request, cancellationToken));

        // The API's period is from and including, up to but not including: Merge keeps the readings on the edges.
        var merged = GlucoseHistory.Merge(state.Readings, from, until, fetched, now - TimeSpan.FromDays(HistoryDays));
        if (!merged.AsSpan().SequenceEqual(state.Readings))
        {
            state.Readings = merged;
            NotifyChanged();
        }
    }

    private void SetStatus(GlucoseSyncStatus status)
    {
        var changed = HasVisibleChange(Status, status);
        Status = status;
        if (changed)
        {
            NotifyChanged();
        }
    }

    private void SetMemberStatus(MemberState state, GlucoseSyncStatus status)
    {
        var changed = HasVisibleChange(state.Status, status);
        state.Status = status;
        if (changed)
        {
            NotifyChanged();
        }
    }

    private static bool HasVisibleChange(GlucoseSyncStatus before, GlucoseSyncStatus after) =>
        after.Problem != before.Problem || after.HistoryLoaded != before.HistoryLoaded || (before.LastSuccess is null) != (after.LastSuccess is null);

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

    public void Dispose()
    {
        refreshLock.Dispose();
        refreshRequested.Dispose();
    }

    /// <summary>
    /// One member's readings in memory (oldest first), how fresh they are, and the member's followers on Dexcom. The fields are
    /// replaced, never changed in place. The followers leave memory with the member.
    /// </summary>
    private sealed class MemberState
    {
        public GlucoseReading[] Readings { get; set; } = [];

        public GlucoseSyncStatus Status { get; set; } = GlucoseSyncStatus.Never;

        public DateTimeOffset? LastDayRefresh { get; set; }

        /// <summary>The followers from the last fetch that succeeded, or null before the first.</summary>
        public IReadOnlyList<GlucoseFollower>? Followers { get; set; }

        /// <summary>When the followers were last asked for, whether it succeeded or not.</summary>
        public DateTimeOffset? FollowersAttempt { get; set; }

        /// <summary>When the followers are fetched again: half an hour after a success, five minutes after a failure.</summary>
        public DateTimeOffset? FollowersDue { get; set; }
    }
}
