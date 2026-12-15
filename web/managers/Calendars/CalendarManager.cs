using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using web.Data.Models;
using web.Extensions;
using web.Infrastructure.Time;
using web.Managers.Calendars.Dtos;
using web.Managers.Calendars.Interfaces;
using web.Managers.Calendars.Rules;
using web.Repositories.CalendarPreferences.Dtos;
using web.Repositories.CalendarPreferences.Interfaces;
using web.Repositories.CalendarSnapshots.Dtos;
using web.Repositories.CalendarSnapshots.Interfaces;
using web.Repositories.GoogleAccounts.Dtos;
using web.Repositories.GoogleAccounts.Interfaces;
using web.Repositories.Households.Interfaces;
using web.Services.Google;
using web.Services.Google.Dtos.OAuth;
using web.Services.Google.Interfaces;

namespace web.Managers.Calendars;

public sealed class CalendarManager : ICalendarManager, IDisposable
{
    public const int DefaultSyncIntervalSeconds = 300;

    /// <summary>Months before and after the current month that are kept locally.</summary>
    internal const int MonthsBack = 2;
    internal const int MonthsAhead = 13;

    /// <summary>The purpose the refresh tokens are encrypted with. Unchanged since the tokens lived in kalender/google-konti.json.</summary>
    internal const string RefreshTokenPurpose = "FamilyHub.Calendar.GoogleRefreshToken.v1";

    private const int ParallelFetches = 4;

    private readonly IGoogleService google;
    private readonly IGoogleAccountRepository accountRepository;
    private readonly ICalendarPreferenceRepository preferenceRepository;
    private readonly ICalendarSnapshotRepository snapshotRepository;
    private readonly IHouseholdRepository householdRepository;
    private readonly IHubClock clock;
    private readonly TimeProvider time;
    private readonly IDataProtector protector;
    private readonly ILogger<CalendarManager> logger;

    private readonly SemaphoreSlim syncGate = new(1, 1);
    private readonly SemaphoreSlim writeGate = new(1, 1);
    private readonly SemaphoreSlim syncRequested = new(0, 1);
    private readonly ConcurrentDictionary<string, AccessToken> accessTokens = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, PendingSignIn> pendingSignIns = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<DateOnly, IReadOnlyList<CalendarEventDto>> extraMonths = new();

    private volatile IReadOnlyList<GoogleAccountDto> accounts = [];
    private volatile IReadOnlyList<CalendarPreferenceDto> preferences = [];
    private volatile CalendarSnapshotDto snapshot = CalendarSnapshotDto.Empty;
    private volatile CalendarSyncStatus status = CalendarSyncStatus.Never;
    private volatile bool isConfigured;
    private int lastSavedFingerprint;

    public CalendarManager(
        IGoogleService google,
        IGoogleAccountRepository accountRepository,
        ICalendarPreferenceRepository preferenceRepository,
        ICalendarSnapshotRepository snapshotRepository,
        IHouseholdRepository householdRepository,
        IHubClock clock,
        TimeProvider time,
        IDataProtectionProvider dataProtection,
        IConfiguration configuration,
        ILogger<CalendarManager> logger)
    {
        this.google = google;
        this.accountRepository = accountRepository;
        this.preferenceRepository = preferenceRepository;
        this.snapshotRepository = snapshotRepository;
        this.householdRepository = householdRepository;
        this.clock = clock;
        this.time = time;
        this.logger = logger;
        protector = dataProtection.CreateProtector(RefreshTokenPurpose);

        var seconds = configuration.GetValue("Calendar:WorkerIntervalSeconds", DefaultSyncIntervalSeconds);
        SyncInterval = TimeSpan.FromSeconds(seconds > 0 ? seconds : DefaultSyncIntervalSeconds);
        lastSavedFingerprint = Fingerprint(snapshot);
    }

    public event Action? Changed;

    public TimeSpan SyncInterval { get; }

    public bool IsConfigured => isConfigured;

    public IReadOnlyList<GoogleAccountDto> Accounts => accounts;

    public CalendarSyncStatus Status => status;

    public bool HasData => snapshot.LastSuccess is not null;

    public IReadOnlyList<CalendarDto> Calendars
    {
        get
        {
            var byCalendar = preferences.ToDictionary(p => p.CalendarId, StringComparer.Ordinal);
            return
            [
                .. snapshot.Sources.Select(source =>
                    new CalendarDto(source, byCalendar.GetValueOrDefault(source.Id) ?? new CalendarPreferenceDto { CalendarId = source.Id })),
            ];
        }
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        accounts = await accountRepository.GetAllAsync(cancellationToken);
        preferences = await preferenceRepository.GetAllAsync(cancellationToken);
        try
        {
            snapshot = await snapshotRepository.GetAsync(cancellationToken) ?? CalendarSnapshotDto.Empty;
        }
        catch (JsonException ex)
        {
            // Only a copy: the next sync fetches everything again.
            logger.LogWarning(ex, "The local copy of the calendar could not be read and is fetched again");
            snapshot = CalendarSnapshotDto.Empty;
        }

        lastSavedFingerprint = Fingerprint(snapshot);
        status = CalendarSyncStatus.Never with { LastSuccess = snapshot.LastSuccess };
        isConfigured = await google.IsConfiguredAsync(cancellationToken);
        NotifyChanged();
    }

    public async Task<bool> CheckConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var configured = await google.IsConfiguredAsync(cancellationToken);
        if (configured != isConfigured)
        {
            isConfigured = configured;
            NotifyChanged();
        }

        return configured;
    }

    public IReadOnlyList<CalendarEventDto> GetEvents(DateOnly from, DateOnly toExclusive)
    {
        var visible = VisibleSources().Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var current = snapshot;
        return
        [
            .. current.Events
                .Concat(extraMonths.Values.SelectMany(e => e))
                .Where(e => visible.Contains(e.CalendarId) && e.StartDate < toExclusive && e.EndDate > from)
                .DistinctBy(e => e.Key)
                .OrderBy(e => e.Start)
                .ThenByDescending(e => e.IsAllDay)
                .ThenBy(e => e.Title, StringComparer.Create(DanishFormatHelper.Culture, ignoreCase: true)),
        ];
    }

    public async Task<bool> EnsureLoadedAsync(DateOnly from, DateOnly toExclusive, CancellationToken cancellationToken = default)
    {
        var current = snapshot;
        var missing = new List<DateOnly>();
        for (var month = MonthStart(from); month < toExclusive; month = month.AddMonths(1))
        {
            var inWindow = month >= current.WindowStart && month < current.WindowEnd;
            if (!inWindow && !extraMonths.ContainsKey(month))
            {
                missing.Add(month);
            }
        }

        if (missing.Count == 0 || accounts.Count == 0)
        {
            return true;
        }

        try
        {
            foreach (var month in missing)
            {
                extraMonths[month] = await FetchEventsAsync(VisibleSources(), month, month.AddMonths(1), cancellationToken);
            }

            NotifyChanged();
            return true;
        }
        catch (Exception ex) when (Classify(ex, cancellationToken) is not null)
        {
            logger.LogWarning(ex, "Could not load calendar events for {From}–{To}", from, toExclusive);
            return false;
        }
    }

    // ------------------------------------------------------------------ accounts

    public async Task<Uri> BeginSignInAsync(Uri redirectUri, CancellationToken cancellationToken = default)
    {
        RemoveExpiredSignIns();
        var state = GoogleSignIn.RandomToken(24);
        var verifier = GoogleSignIn.RandomToken(48);
        var url = await google.CreateAuthorizationUrlAsync(new AuthorizationUrlRequestDto
        {
            RedirectUri = redirectUri,
            State = state,
            CodeVerifier = verifier,
        }, cancellationToken);

        pendingSignIns[state] = new PendingSignIn(verifier, redirectUri, time.GetUtcNow() + GoogleSignIn.Lifetime);
        return url;
    }

    public async Task<GoogleAccountDto?> CompleteSignInAsync(string state, string code, CancellationToken cancellationToken = default)
    {
        if (!pendingSignIns.TryRemove(state, out var signIn) || signIn.ExpiresAt < time.GetUtcNow())
        {
            return null;
        }

        var result = await google.ExchangeCodeAsync(new ExchangeCodeRequestDto
        {
            Code = code,
            RedirectUri = signIn.RedirectUri,
            CodeVerifier = signIn.Verifier,
        }, cancellationToken);

        GoogleAccountDto saved;
        await writeGate.WaitAsync(cancellationToken);
        try
        {
            saved = await accountRepository.SaveAsync(new GoogleAccountDto
            {
                GoogleUserId = result.AccountId,
                Email = result.Email,
                ProtectedRefreshToken = protector.Protect(result.RefreshToken),
                ConnectedAt = time.GetUtcNow().UtcDateTime,
            }, cancellationToken);
            accounts = await accountRepository.GetAllAsync(cancellationToken);
        }
        finally
        {
            writeGate.Release();
        }

        accessTokens[saved.GoogleUserId] = new AccessToken(result.AccessToken, ExpiresAt(result.ExpiresIn));
        NotifyChanged();
        RequestSync();
        return saved;
    }

    public async Task RemoveAccountAsync(GoogleAccountDto account, CancellationToken cancellationToken = default)
    {
        await writeGate.WaitAsync(cancellationToken);
        try
        {
            await accountRepository.DeleteAsync(account.Id, cancellationToken);
            accounts = await accountRepository.GetAllAsync(cancellationToken);
        }
        finally
        {
            writeGate.Release();
        }

        accessTokens.TryRemove(account.GoogleUserId, out _);
        extraMonths.Clear();

        var current = snapshot;
        var removed = current.Sources.Where(s => s.AccountId == account.GoogleUserId).Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        snapshot = current with
        {
            Sources = [.. current.Sources.Where(s => s.AccountId != account.GoogleUserId)],
            Events = [.. current.Events.Where(e => !removed.Contains(e.CalendarId))],
        };
        await SaveSnapshotAsync();
        NotifyChanged();
        RequestSync();
    }

    public async Task RestoreAccountAsync(GoogleAccountDto account, CancellationToken cancellationToken = default)
    {
        await writeGate.WaitAsync(cancellationToken);
        try
        {
            await accountRepository.SaveAsync(account, cancellationToken);
            accounts = await accountRepository.GetAllAsync(cancellationToken);
        }
        finally
        {
            writeGate.Release();
        }

        NotifyChanged();
        RequestSync();
    }

    // ------------------------------------------------------------------ calendars and events

    public async Task UpdatePreferenceAsync(string calendarId, Func<CalendarPreferenceDto, CalendarPreferenceDto> update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        bool becameVisible;
        await writeGate.WaitAsync(cancellationToken);
        try
        {
            var existing = preferences.FirstOrDefault(p => p.CalendarId == calendarId) ?? new CalendarPreferenceDto { CalendarId = calendarId };
            var updated = update(existing) with { CalendarId = calendarId };
            becameVisible = updated.Visible && !existing.Visible;
            await preferenceRepository.SaveAsync([updated], cancellationToken);
            preferences = preferences.Any(p => p.CalendarId == calendarId)
                ? [.. preferences.Select(p => p.CalendarId == calendarId ? updated : p)]
                : [.. preferences, updated];
        }
        finally
        {
            writeGate.Release();
        }

        NotifyChanged();

        // Events are only fetched for visible calendars.
        if (becameVisible)
        {
            RequestSync();
        }
    }

    public async Task<CalendarEventDto> AddEventAsync(CalendarEventDraft newEvent, CancellationToken cancellationToken = default)
    {
        var account = WritableAccount(newEvent.CalendarId);
        var request = GoogleEventMapping.ToInsertRequest(newEvent, clock.TimeZone);
        var created = await WithAccessTokenAsync(account, token => google.InsertEventAsync(token, newEvent.CalendarId, request, cancellationToken), cancellationToken);
        var result = ToSavedEvent(created, newEvent.CalendarId);
        ReplaceLocal(result.Key, result);
        return result;
    }

    public bool CanChange(CalendarEventDto calendarEvent) =>
        calendarEvent.Restriction == EventRestriction.None && snapshot.Sources.Any(s => s.Id == calendarEvent.CalendarId && s.CanWrite);

    public async Task<CalendarEventDto> UpdateEventAsync(CalendarEventDto original, CalendarEventDraft changes, CancellationToken cancellationToken = default)
    {
        var request = GoogleEventMapping.ToPatchRequest(original, changes, clock.TimeZone);
        if (request.IsEmpty)
        {
            return original;
        }

        var account = WritableAccount(original.CalendarId);
        var patched = await WithAccessTokenAsync(account, token => google.PatchEventAsync(token, original.CalendarId, original.Id, request, cancellationToken), cancellationToken);
        var updated = ToSavedEvent(patched, original.CalendarId);
        ReplaceLocal(original.Key, updated);
        return updated;
    }

    public async Task DeleteEventAsync(CalendarEventDto calendarEvent, CancellationToken cancellationToken = default)
    {
        var account = WritableAccount(calendarEvent.CalendarId);
        await WithAccessTokenAsync(account, async token =>
        {
            await google.DeleteEventAsync(token, calendarEvent.CalendarId, calendarEvent.Id, cancellationToken);
            return true;
        }, cancellationToken);
        ReplaceLocal(calendarEvent.Key, null);
    }

    public async Task<CalendarEventDto> RestoreEventAsync(CalendarEventDto calendarEvent, CancellationToken cancellationToken = default)
    {
        var account = WritableAccount(calendarEvent.CalendarId);
        var patched = await WithAccessTokenAsync(account,
            token => google.PatchEventAsync(token, calendarEvent.CalendarId, calendarEvent.Id, GoogleEventMapping.RestoreRequest(), cancellationToken), cancellationToken);
        var restored = ToSavedEvent(patched, calendarEvent.CalendarId);
        ReplaceLocal(calendarEvent.Key, restored);
        return restored;
    }

    // Google answers with the saved event. It is always an appointment, so null here means an answer Family Hub cannot use.
    private CalendarEventDto ToSavedEvent(Services.Google.Dtos.Events.EventDto saved, string calendarId) =>
        GoogleEventMapping.ToEvent(saved, calendarId, clock.TimeZone)
            ?? throw new InvalidOperationException("Google gemte ikke aftalen.");

    private GoogleAccountDto WritableAccount(string calendarId)
    {
        var source = snapshot.Sources.FirstOrDefault(s => s.Id == calendarId && s.CanWrite)
            ?? throw new InvalidOperationException("Kalenderen kan ikke ændres herfra.");
        return accounts.FirstOrDefault(a => a.GoogleUserId == source.AccountId)
            ?? throw new InvalidOperationException("Google-kontoen er ikke forbundet.");
    }

    /// <summary>Shows a change made from the screen at once, without waiting for the next sync.</summary>
    private void ReplaceLocal(string key, CalendarEventDto? replacement)
    {
        var current = snapshot;
        var events = current.Events.Where(e => e.Key != key);
        if (replacement is not null && replacement.StartDate < current.WindowEnd && replacement.EndDate > current.WindowStart)
        {
            events = events.Append(replacement);
        }

        snapshot = current with { Events = [.. events] };

        foreach (var (month, list) in extraMonths)
        {
            if (list.Any(e => e.Key == key))
            {
                extraMonths[month] = [.. list.Where(e => e.Key != key)];
            }
        }

        if (replacement is not null && extraMonths.TryGetValue(MonthStart(replacement.StartDate), out var monthEvents))
        {
            extraMonths[MonthStart(replacement.StartDate)] = [.. monthEvents, replacement];
        }

        NotifyChanged();

        // A sync that was already running may not have seen the change. One more round makes sure it stays.
        RequestSync();
    }

    // ------------------------------------------------------------------ synchronisation

    public void RequestSync()
    {
        try
        {
            if (syncRequested.CurrentCount == 0)
            {
                syncRequested.Release();
            }
        }
        catch (SemaphoreFullException)
        {
            // Already requested.
        }
    }

    public async Task WaitForNextSyncAsync(CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var delay = Task.Delay(SyncInterval, time, linked.Token);
        var requested = syncRequested.WaitAsync(linked.Token);
        await Task.WhenAny(delay, requested);
        await linked.CancelAsync();
        cancellationToken.ThrowIfCancellationRequested();
    }

    public async Task SyncAsync(CancellationToken cancellationToken = default)
    {
        if (accounts.Count == 0 || !await CheckConfigurationAsync(cancellationToken))
        {
            return;
        }

        await syncGate.WaitAsync(cancellationToken);
        try
        {
            SetStatus(status with { IsSyncing = true });
            var problem = await SyncCoreAsync(cancellationToken);
            var now = clock.Now;
            var succeeded = problem is SyncProblem.None or SyncProblem.NeedsReconnect;
            if (succeeded)
            {
                snapshot = snapshot with { LastSuccess = now };
            }

            await SaveSnapshotAsync();

            SetStatus(new CalendarSyncStatus
            {
                LastAttempt = now,
                LastSuccess = succeeded ? now : status.LastSuccess,
                Problem = problem,
            });
        }
        finally
        {
            if (status.IsSyncing)
            {
                SetStatus(status with { IsSyncing = false });
            }

            syncGate.Release();
        }
    }

    private async Task<SyncProblem> SyncCoreAsync(CancellationToken cancellationToken)
    {
        var problem = SyncProblem.None;
        var previous = snapshot;
        var sources = new List<CalendarSourceDto>();
        var failedAccounts = new HashSet<string>(StringComparer.Ordinal);

        // 1. Which calendars does each account see?
        foreach (var account in accounts)
        {
            if (account.NeedsReconnect)
            {
                problem = Worst(problem, SyncProblem.NeedsReconnect);
                failedAccounts.Add(account.GoogleUserId);
                sources.AddRange(previous.Sources.Where(s => s.AccountId == account.GoogleUserId));
                continue;
            }

            try
            {
                var calendars = await WithAccessTokenAsync(account, token => google.ListCalendarsAsync(token, cancellationToken), cancellationToken);
                sources.AddRange(calendars.Select(c => GoogleEventMapping.ToSource(c, account.GoogleUserId)).OfType<CalendarSourceDto>());
            }
            catch (Exception ex) when (Classify(ex, cancellationToken) is { } kind)
            {
                problem = Worst(problem, kind);
                failedAccounts.Add(account.GoogleUserId);
                sources.AddRange(previous.Sources.Where(s => s.AccountId == account.GoogleUserId));
                if (kind == SyncProblem.NeedsReconnect)
                {
                    await MarkNeedsReconnectAsync(account);
                }
                else
                {
                    logger.LogWarning(ex, "Could not list calendars for Google account {AccountId}", account.Id);
                }
            }
        }

        var merged = CalendarSources.Merge(sources, accounts);
        await EnsurePreferencesAsync(merged, cancellationToken);

        // 2. Events for the visible calendars.
        var visibleIds = preferences.Where(p => p.Visible).Select(p => p.CalendarId).ToHashSet(StringComparer.Ordinal);
        var today = clock.Today;
        var windowStart = MonthStart(today).AddMonths(-MonthsBack);
        var windowEnd = MonthStart(today).AddMonths(MonthsAhead);
        var events = new ConcurrentBag<CalendarEventDto>();
        var fetchProblem = SyncProblem.None;
        var fetchGate = new Lock();

        await Parallel.ForEachAsync(
            merged.Where(s => visibleIds.Contains(s.Id)),
            new ParallelOptions { MaxDegreeOfParallelism = ParallelFetches, CancellationToken = cancellationToken },
            async (source, token) =>
            {
                IEnumerable<CalendarEventDto> result;
                if (failedAccounts.Contains(source.AccountId))
                {
                    result = previous.Events.Where(e => e.CalendarId == source.Id);
                }
                else
                {
                    try
                    {
                        result = await FetchEventsAsync([source], windowStart, windowEnd, token);
                    }
                    catch (Exception ex) when (Classify(ex, token) is { } kind)
                    {
                        // The calendar's id and name can be personal data, so only the account's own id is logged.
                        logger.LogWarning(ex, "Could not fetch events for a calendar in Google account {AccountId}",
                            accounts.FirstOrDefault(a => a.GoogleUserId == source.AccountId)?.Id);
                        lock (fetchGate)
                        {
                            fetchProblem = Worst(fetchProblem, kind);
                        }

                        result = previous.Events.Where(e => e.CalendarId == source.Id);
                    }
                }

                foreach (var e in result)
                {
                    events.Add(e);
                }
            });

        snapshot = previous with
        {
            WindowStart = windowStart,
            WindowEnd = windowEnd,
            Sources = merged,
            Events = [.. events.DistinctBy(e => e.Key).OrderBy(e => e.Start)],
        };
        extraMonths.Clear();
        NotifyChanged();

        return Worst(problem, fetchProblem);
    }

    // A calendar without saved choices is visible (the default).
    private IReadOnlyList<CalendarSourceDto> VisibleSources()
    {
        var byCalendar = preferences.ToDictionary(p => p.CalendarId, StringComparer.Ordinal);
        return [.. snapshot.Sources.Where(s => byCalendar.GetValueOrDefault(s.Id)?.Visible ?? true)];
    }

    private async Task<IReadOnlyList<CalendarEventDto>> FetchEventsAsync(IEnumerable<CalendarSourceDto> sources, DateOnly from, DateOnly toExclusive, CancellationToken cancellationToken)
    {
        var start = GoogleEventMapping.LocalMidnight(from, clock.TimeZone);
        var end = GoogleEventMapping.LocalMidnight(toExclusive, clock.TimeZone);
        var result = new List<CalendarEventDto>();
        foreach (var source in sources)
        {
            var account = accounts.FirstOrDefault(a => a.GoogleUserId == source.AccountId && !a.NeedsReconnect);
            if (account is null)
            {
                continue;
            }

            var events = await WithAccessTokenAsync(account, token => google.ListEventsAsync(token, source.Id, start, end, cancellationToken), cancellationToken);
            result.AddRange(events.Select(e => GoogleEventMapping.ToEvent(e, source.Id, clock.TimeZone)).OfType<CalendarEventDto>());
        }

        return result;
    }

    private async Task EnsurePreferencesAsync(IReadOnlyList<CalendarSourceDto> sources, CancellationToken cancellationToken)
    {
        var known = preferences.Select(p => p.CalendarId).ToHashSet(StringComparer.Ordinal);
        var found = sources.Where(s => !known.Contains(s.Id)).ToList();
        if (found.Count == 0)
        {
            return;
        }

        await writeGate.WaitAsync(cancellationToken);
        try
        {
            var members = (await householdRepository.GetAsync(cancellationToken))?.Members ?? [];
            var list = preferences.ToList();
            var added = new List<CalendarPreferenceDto>();
            foreach (var source in found)
            {
                var member = CalendarMatching.GuessMember(source, members);
                var preference = new CalendarPreferenceDto
                {
                    CalendarId = source.Id,
                    Visible = source.SelectedInGoogle,
                    MemberId = member?.Id,
                    Color = member is null ? CalendarMatching.NextSharedColor(members, list) : MemberColor.Stone,
                };
                list.Add(preference);
                added.Add(preference);
            }

            await preferenceRepository.SaveAsync(added, cancellationToken);
            preferences = list;
        }
        finally
        {
            writeGate.Release();
        }
    }

    private async Task<T> WithAccessTokenAsync<T>(GoogleAccountDto account, Func<string, Task<T>> call, CancellationToken cancellationToken)
    {
        var token = await GetAccessTokenAsync(account, forceRefresh: false, cancellationToken);
        try
        {
            return await call(token);
        }
        catch (GoogleException ex) when (ex.Kind == GoogleErrorKind.AccessTokenRejected)
        {
            // The access token was rejected early. Get a new one and try once more.
            token = await GetAccessTokenAsync(account, forceRefresh: true, cancellationToken);
            return await call(token);
        }
    }

    private async Task<string> GetAccessTokenAsync(GoogleAccountDto account, bool forceRefresh, CancellationToken cancellationToken)
    {
        if (!forceRefresh && accessTokens.TryGetValue(account.GoogleUserId, out var cached) && cached.ExpiresAt > time.GetUtcNow().AddMinutes(1))
        {
            return cached.Value;
        }

        // Throws CryptographicException when the keys are gone (e.g. app.db restored from an older backup). The account must then be connected again.
        var refreshToken = protector.Unprotect(account.ProtectedRefreshToken);
        var fresh = await google.RefreshAccessTokenAsync(refreshToken, cancellationToken);
        accessTokens[account.GoogleUserId] = new AccessToken(fresh.AccessToken, ExpiresAt(fresh.ExpiresIn));
        return fresh.AccessToken;
    }

    private DateTimeOffset ExpiresAt(int expiresInSeconds) => time.GetUtcNow().AddSeconds(Math.Max(60, expiresInSeconds));

    private async Task MarkNeedsReconnectAsync(GoogleAccountDto account)
    {
        if (accounts.FirstOrDefault(a => a.Id == account.Id) is not { NeedsReconnect: false } current)
        {
            return;
        }

        logger.LogWarning("Google account {AccountId} must be connected again", current.Id);
        accessTokens.TryRemove(current.GoogleUserId, out _);
        await writeGate.WaitAsync();
        try
        {
            await accountRepository.SaveAsync(current with { NeedsReconnect = true });
            accounts = await accountRepository.GetAllAsync();
        }
        finally
        {
            writeGate.Release();
        }

        NotifyChanged();
    }

    /// <summary>Writes the local copy, only when something actually changed.</summary>
    private async Task SaveSnapshotAsync()
    {
        var current = snapshot;
        var fingerprint = Fingerprint(current);
        if (fingerprint == lastSavedFingerprint)
        {
            return;
        }

        try
        {
            await snapshotRepository.SaveAsync(current);
            lastSavedFingerprint = fingerprint;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Only a copy: the screen keeps the events in memory, and the next sync tries again.
            logger.LogWarning(ex, "Could not save the local copy of the calendar");
        }
    }

    internal static int Fingerprint(CalendarSnapshotDto value)
    {
        // LastSuccess itself changes every sync; only whether there has been one counts.
        var hash = new HashCode();
        hash.Add(value.LastSuccess is null);
        hash.Add(value.WindowStart);
        hash.Add(value.WindowEnd);
        foreach (var source in value.Sources)
        {
            hash.Add(source);
        }

        foreach (var e in value.Events)
        {
            hash.Add(e);
        }

        return hash.ToHashCode();
    }

    private static SyncProblem? Classify(Exception ex, CancellationToken cancellationToken) => ex switch
    {
        OperationCanceledException when cancellationToken.IsCancellationRequested => null,
        GoogleException { Kind: GoogleErrorKind.NeedsReconnect } => SyncProblem.NeedsReconnect,
        CryptographicException => SyncProblem.NeedsReconnect,
        GoogleException { Kind: GoogleErrorKind.Unreachable or GoogleErrorKind.Timeout } => SyncProblem.Offline,
        GoogleException => SyncProblem.Failed,
        _ => null,
    };

    private static SyncProblem Worst(SyncProblem a, SyncProblem b) => (SyncProblem)Math.Max((int)a, (int)b);

    private static DateOnly MonthStart(DateOnly date) => new(date.Year, date.Month, 1);

    private void RemoveExpiredSignIns()
    {
        var now = time.GetUtcNow();
        foreach (var (key, value) in pendingSignIns)
        {
            if (value.ExpiresAt < now)
            {
                pendingSignIns.TryRemove(key, out _);
            }
        }
    }

    private void SetStatus(CalendarSyncStatus value)
    {
        status = value;
        NotifyChanged();
    }

    private void NotifyChanged()
    {
        if (Changed is not { } handlers)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList().Cast<Action>())
        {
            try
            {
                handler();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Calendar change subscriber failed");
            }
        }
    }

    public void Dispose()
    {
        syncGate.Dispose();
        writeGate.Dispose();
        syncRequested.Dispose();
    }

    private sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

    private sealed record PendingSignIn(string Verifier, Uri RedirectUri, DateTimeOffset ExpiresAt);
}
