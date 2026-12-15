using System.Collections.Concurrent;
using web.Infrastructure.Time;
using web.Managers.SchoolCalendars.Dtos;
using web.Managers.SchoolCalendars.Interfaces;
using web.Managers.SchoolCalendars.Rules;
using web.Managers.SchoolSchedules.Rules;
using web.Repositories.SchoolCalendarCaches.Dtos;
using web.Repositories.SchoolCalendarCaches.Interfaces;
using web.Repositories.SchoolSchedules.Dtos;
using web.Repositories.SchoolSchedules.Interfaces;
using web.Services.SchoolCalendar;
using web.Services.SchoolCalendar.Interfaces;

namespace web.Managers.SchoolCalendars;

/// <summary>
/// Fetches the calendar links of gymnasium and university schedules – every 30 minutes in the background
/// (<c>SchoolCalendarSyncWorker</c>), at once when a link is added, or with "Opdater nu". The lessons are kept in memory and
/// in app.db (SchoolCalendarCaches), so the timetable still shows when the school's server is down or after a restart.
/// The link holds a private key: it is never logged, only its host.
/// Every fetch is compared with the one before: changes in the week on the screen (from today) wait in
/// <see cref="ChangesFor"/> until someone taps "Markér som set" (<see cref="AcknowledgeAsync"/>) or the day has passed.
/// Everything that changes one schedule's lessons runs under that schedule's lock, so "Opdater nu", the worker and
/// "Markér som set" never overwrite each other. The schedules are read through their repository (no manager calls another).
/// </summary>
public sealed class SchoolCalendarManager(
    ISchoolCalendarService schoolCalendarService,
    ISchoolScheduleRepository scheduleRepository,
    ISchoolCalendarCacheRepository cacheRepository,
    IHubClock clock,
    ILogger<SchoolCalendarManager> logger) : ISchoolCalendarManager
{
    /// <summary>A calendar changes rarely – twice an hour is plenty.</summary>
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);

    /// <summary>After a failure, try again a little sooner.</summary>
    public static readonly TimeSpan RetryInterval = TimeSpan.FromMinutes(10);

    /// <summary>The page shows this week (and the widget tomorrow) – keep a little before and a few months ahead.</summary>
    public static readonly TimeSpan KeepBefore = TimeSpan.FromDays(14);
    public static readonly TimeSpan KeepAfter = TimeSpan.FromDays(120);

    private readonly ConcurrentDictionary<Guid, IReadOnlyList<FeedEventDto>> events = new();
    private readonly ConcurrentDictionary<Guid, FeedStatus> statuses = new();
    private readonly ConcurrentDictionary<Guid, IReadOnlyList<FeedChangeDto>> changes = new();
    private readonly ConcurrentDictionary<Guid, string> sources = new();
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> locks = new();
    private readonly SemaphoreSlim refreshDueLock = new(1, 1);

    public event Action? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        // Only schedules that use their link – a cache left from a removed link shows nothing, as before.
        var linked = (await scheduleRepository.GetAllAsync(cancellationToken)).Where(s => s.UsesFeed).Select(s => s.Id).ToHashSet();
        foreach (var cache in await cacheRepository.GetAllAsync(cancellationToken))
        {
            if (!linked.Contains(cache.ScheduleId))
            {
                continue;
            }

            events[cache.ScheduleId] = cache.Events;
            statuses[cache.ScheduleId] = new FeedStatus { LastSuccess = ToHouseholdTime(cache.FetchedAt) };
            changes[cache.ScheduleId] = cache.Changes;
            if (cache.Source is { } source)
            {
                sources[cache.ScheduleId] = source;
            }
        }

        Changed?.Invoke();
    }

    public IReadOnlyList<FeedEventDto> EventsFor(Guid scheduleId) => events.GetValueOrDefault(scheduleId) ?? [];

    public FeedStatus StatusOf(Guid scheduleId) => statuses.GetValueOrDefault(scheduleId) ?? FeedStatus.Never;

    public IReadOnlyList<FeedChangeDto> ChangesFor(Guid scheduleId)
    {
        var today = clock.Today;
        return [.. (changes.GetValueOrDefault(scheduleId) ?? []).Where(c => c.Date >= today)];
    }

    public async Task AcknowledgeAsync(Guid scheduleId, CancellationToken cancellationToken = default)
    {
        var gate = LockOf(scheduleId);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (ChangesFor(scheduleId).Count == 0)
            {
                return;
            }

            changes[scheduleId] = [];
            Changed?.Invoke();
            await SaveCacheAsync(scheduleId, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<IReadOnlyList<FeedEventDto>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        if (!SchoolCalendarLinks.TryNormalize(url, out var address))
        {
            throw SchoolCalendarException.InvalidLink();
        }

        var now = clock.Now;
        var fetched = await schoolCalendarService.GetEventsAsync(address, now - KeepBefore, now + KeepAfter, clock.TimeZone, cancellationToken);
        return [.. fetched.Select(o => new FeedEventDto(
            TimeZoneInfo.ConvertTime(o.Start, clock.TimeZone).DateTime,
            TimeZoneInfo.ConvertTime(o.End, clock.TimeZone).DateTime,
            o.Title,
            o.Location,
            o.Key,
            o.Description))];
    }

    public async Task SaveAsync(Guid scheduleId, IReadOnlyList<FeedEventDto> fetched, CancellationToken cancellationToken = default)
    {
        var gate = LockOf(scheduleId);
        await gate.WaitAsync(cancellationToken);
        try
        {
            var schedule = await scheduleRepository.GetByIdAsync(scheduleId, cancellationToken);
            await StoreAsync(scheduleId, schedule?.FeedUrl, fetched, [], cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The week on the screen from today – where a change needs the family's attention.</summary>
    internal (DateTime From, DateTime To) WatchedWindow()
    {
        var today = clock.Today;
        return (today.ToDateTime(TimeOnly.MinValue), ScheduleRules.DisplayedMonday(today).AddDays(7).ToDateTime(TimeOnly.MinValue));
    }

    public async Task RefreshAsync(Guid scheduleId, CancellationToken cancellationToken = default)
    {
        var gate = LockOf(scheduleId);
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (await scheduleRepository.GetByIdAsync(scheduleId, cancellationToken) is { UsesFeed: true } schedule)
            {
                await RefreshLockedAsync(schedule, cancellationToken);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RefreshDueAsync(CancellationToken cancellationToken = default)
    {
        if (!await refreshDueLock.WaitAsync(0, cancellationToken))
        {
            return;
        }

        try
        {
            var now = clock.Now;
            foreach (var schedule in (await scheduleRepository.GetAllAsync(cancellationToken)).Where(s => s.UsesFeed))
            {
                var status = StatusOf(schedule.Id);
                var wait = status.Problem == SchoolCalendarProblem.None ? RefreshInterval : RetryInterval;
                if (status.LastAttempt is { } last && now - last < wait)
                {
                    continue;
                }

                // One at a time; a schedule someone is fetching with "Opdater nu" right now is left for the next round.
                var gate = LockOf(schedule.Id);
                if (!await gate.WaitAsync(0, cancellationToken))
                {
                    continue;
                }

                try
                {
                    await RefreshLockedAsync(schedule, cancellationToken);
                }
                finally
                {
                    gate.Release();
                }
            }
        }
        finally
        {
            refreshDueLock.Release();
        }
    }

    // Call with the schedule's lock held.
    private async Task RefreshLockedAsync(SchoolScheduleDto schedule, CancellationToken cancellationToken)
    {
        var now = clock.Now;
        try
        {
            var fetched = await FetchAsync(schedule.FeedUrl!, cancellationToken);

            // Compare with the last fetch – unless there is none, or it came from another address (then this is the starting point).
            var pending = changes.GetValueOrDefault(schedule.Id) ?? [];
            if (StatusOf(schedule.Id).LastSuccess is not null && sources.GetValueOrDefault(schedule.Id) == SchoolCalendarLinks.SourceOf(schedule.FeedUrl))
            {
                var (from, to) = WatchedWindow();
                pending = FeedChanges.Merge(pending, FeedChanges.Detect(EventsFor(schedule.Id), fetched, from, to, now), clock.Today);
            }
            else
            {
                pending = [];
            }

            await StoreAsync(schedule.Id, schedule.FeedUrl, fetched, pending, cancellationToken);
        }
        catch (SchoolCalendarException ex)
        {
            logger.Log(ex.Problem == SchoolCalendarProblem.Offline ? LogLevel.Information : LogLevel.Warning, ex.InnerException,
                "School calendar from {Host} could not be fetched: {Problem}", SchoolCalendarLinks.HostOf(schedule.FeedUrl!), ex.Problem);
            statuses[schedule.Id] = StatusOf(schedule.Id) with { LastAttempt = now, Problem = ex.Problem };
            Changed?.Invoke();
        }
    }

    private async Task StoreAsync(Guid scheduleId, string? feedUrl, IReadOnlyList<FeedEventDto> fetched, IReadOnlyList<FeedChangeDto> pending, CancellationToken cancellationToken)
    {
        var now = clock.Now;
        events[scheduleId] = fetched;
        changes[scheduleId] = pending;
        if (SchoolCalendarLinks.SourceOf(feedUrl) is { } source)
        {
            sources[scheduleId] = source;
        }

        statuses[scheduleId] = new FeedStatus { LastSuccess = now, LastAttempt = now };
        Changed?.Invoke();
        await SaveCacheAsync(scheduleId, cancellationToken);
    }

    private Task SaveCacheAsync(Guid scheduleId, CancellationToken cancellationToken) =>
        cacheRepository.SaveAsync(new SchoolCalendarCacheDto
        {
            ScheduleId = scheduleId,
            FetchedAt = (StatusOf(scheduleId).LastSuccess ?? clock.Now).UtcDateTime,
            Events = EventsFor(scheduleId),
            Changes = changes.GetValueOrDefault(scheduleId) ?? [],
            Source = sources.GetValueOrDefault(scheduleId),
        }, cancellationToken);

    private SemaphoreSlim LockOf(Guid scheduleId) => locks.GetOrAdd(scheduleId, _ => new SemaphoreSlim(1, 1));

    private DateTimeOffset ToHouseholdTime(DateTime utc) =>
        TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)), clock.TimeZone);
}
