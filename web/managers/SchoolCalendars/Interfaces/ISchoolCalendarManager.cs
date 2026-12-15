using web.Managers.SchoolCalendars.Dtos;
using web.Repositories.SchoolCalendarCaches.Dtos;

namespace web.Managers.SchoolCalendars.Interfaces;

public interface ISchoolCalendarManager
{
    /// <summary>Raised after a fetch (success or failure) or a change – from a background thread; components use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>Reads the last fetched lessons from the database. Called once at startup, after the old data is imported.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>The lessons in the schedule's calendar, oldest first – empty when not fetched yet.</summary>
    IReadOnlyList<FeedEventDto> EventsFor(Guid scheduleId);

    FeedStatus StatusOf(Guid scheduleId);

    /// <summary>Changes in the calendar that nobody has marked as seen yet – today and later, oldest first.</summary>
    IReadOnlyList<FeedChangeDto> ChangesFor(Guid scheduleId);

    /// <summary>"Markér som set": the warning goes away on every screen.</summary>
    Task AcknowledgeAsync(Guid scheduleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads and reads a link without saving anything – used when a link is added.
    /// Throws <c>SchoolCalendarException</c> with a Danish message for the screen.
    /// </summary>
    Task<IReadOnlyList<FeedEventDto>> FetchAsync(string url, CancellationToken cancellationToken = default);

    /// <summary>
    /// Keeps lessons fetched when a link is added. A new link is the starting point: nothing in it counts as a change.
    /// Save the link on the schedule first – the cache remembers which address the lessons came from.
    /// </summary>
    Task SaveAsync(Guid scheduleId, IReadOnlyList<FeedEventDto> fetched, CancellationToken cancellationToken = default);

    /// <summary>Fetches one schedule's calendar now ("Opdater nu"). Failures are kept in the status, not thrown.</summary>
    Task RefreshAsync(Guid scheduleId, CancellationToken cancellationToken = default);

    /// <summary>Every linked schedule that is due – called by the worker. A schedule being fetched right now is left for the next round.</summary>
    Task RefreshDueAsync(CancellationToken cancellationToken = default);
}
