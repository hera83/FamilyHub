using web.Managers.Calendars.Dtos;
using web.Repositories.CalendarPreferences.Dtos;
using web.Repositories.CalendarSnapshots.Dtos;
using web.Repositories.GoogleAccounts.Dtos;

namespace web.Managers.Calendars.Interfaces;

/// <summary>
/// The family calendar, shared by every screen (singleton). Keeps the connected Google accounts, the family's choices per calendar and a
/// local copy of the events around today, so the screen shows the calendar at once, also after a restart without internet.
/// <c>CalendarSyncWorker</c> refreshes it in the background, and <see cref="Changed"/> tells the screens.
/// </summary>
public interface ICalendarManager
{
    /// <summary>Raised after anything changed (events, calendars, accounts, status). May come from any thread.</summary>
    event Action? Changed;

    /// <summary>How often the calendar is synchronised (<c>Calendar:WorkerIntervalSeconds</c>).</summary>
    TimeSpan SyncInterval { get; }

    /// <summary>The Google OAuth client is set up. Checked at start-up, at every sync and by <see cref="CheckConfigurationAsync"/>.</summary>
    bool IsConfigured { get; }

    IReadOnlyList<GoogleAccountDto> Accounts { get; }

    CalendarSyncStatus Status { get; }

    /// <summary>Events have been fetched at least once (now or before a restart).</summary>
    bool HasData { get; }

    /// <summary>All calendars from the connected accounts with the family's choices. The screens join them with the household (<c>CalendarOwners</c>).</summary>
    IReadOnlyList<CalendarDto> Calendars { get; }

    /// <summary>Reads accounts, choices and the local copy from app.db. Called once at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Checks the Google configuration again (a new key file works without a restart). Returns <see cref="IsConfigured"/>.</summary>
    Task<bool> CheckConfigurationAsync(CancellationToken cancellationToken = default);

    /// <summary>Events from visible calendars touching [<paramref name="from"/>, <paramref name="toExclusive"/>), in start order.</summary>
    IReadOnlyList<CalendarEventDto> GetEvents(DateOnly from, DateOnly toExclusive);

    /// <summary>Makes sure events for a period outside the local window are loaded. False if they could not be fetched.</summary>
    Task<bool> EnsureLoadedAsync(DateOnly from, DateOnly toExclusive, CancellationToken cancellationToken = default);

    /// <summary>Starts connecting a Google account. Returns Google's sign-in page.</summary>
    Task<Uri> BeginSignInAsync(Uri redirectUri, CancellationToken cancellationToken = default);

    /// <summary>Finishes the sign-in, stores the account and starts fetching its calendars. Null if the sign-in is unknown or has expired.</summary>
    Task<GoogleAccountDto?> CompleteSignInAsync(string state, string code, CancellationToken cancellationToken = default);

    /// <summary>Removes the account and its calendars right away (offer "Fortryd").</summary>
    Task RemoveAccountAsync(GoogleAccountDto account, CancellationToken cancellationToken = default);

    /// <summary>Undo for <see cref="RemoveAccountAsync"/>.</summary>
    Task RestoreAccountAsync(GoogleAccountDto account, CancellationToken cancellationToken = default);

    Task UpdatePreferenceAsync(string calendarId, Func<CalendarPreferenceDto, CalendarPreferenceDto> update, CancellationToken cancellationToken = default);

    /// <summary>Adds an appointment in Google and shows it right away.</summary>
    Task<CalendarEventDto> AddEventAsync(CalendarEventDraft newEvent, CancellationToken cancellationToken = default);

    /// <summary>The appointment may be changed or deleted from the screen.</summary>
    bool CanChange(CalendarEventDto calendarEvent);

    /// <summary>
    /// Changes title and time in Google and shows it right away. Location, description and guests stay as they are.
    /// An occurrence of a recurring event changes on its own; the rest of the series stays.
    /// </summary>
    Task<CalendarEventDto> UpdateEventAsync(CalendarEventDto original, CalendarEventDraft changes, CancellationToken cancellationToken = default);

    /// <summary>Deletes the appointment (or this occurrence) in Google and removes it right away (offer "Fortryd").</summary>
    Task DeleteEventAsync(CalendarEventDto calendarEvent, CancellationToken cancellationToken = default);

    /// <summary>Undo for <see cref="DeleteEventAsync"/>.</summary>
    Task<CalendarEventDto> RestoreEventAsync(CalendarEventDto calendarEvent, CancellationToken cancellationToken = default);

    /// <summary>Asks the background worker to synchronise as soon as possible.</summary>
    void RequestSync();

    /// <summary>Waits until the next regular sync is due or one is requested.</summary>
    Task WaitForNextSyncAsync(CancellationToken cancellationToken);

    /// <summary>Fetches calendars and events from every connected account. Safe to call at any time.</summary>
    Task SyncAsync(CancellationToken cancellationToken = default);
}
