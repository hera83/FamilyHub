using web.Managers.Glucose.Dtos;

namespace web.Managers.Glucose.Interfaces;

/// <summary>
/// The glucose readings for every screen (singleton): the family's members in the glucose API, and one copy in memory per member
/// shown (90 days ≈ 26,000 readings each), kept fresh by <c>GlucoseSyncWorker</c> once a minute, so ten open screens still make
/// one round a minute. The readings are health data: they are never stored or logged and are fetched again after a restart.
/// Also owns the family's settings (target range, graph and the members shown) in app.db.
/// </summary>
public interface IGlucoseManager
{
    /// <summary>Raised after anything changed (members, readings, status, settings). May come from any thread: use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>The glucose API's key and address are in place. Checked at start-up and at every refresh.</summary>
    bool IsConfigured { get; }

    GlucoseSettings Settings { get; }

    /// <summary>
    /// The connection as a whole: the last round and the problems that hit every member (not set up, offline, the key refused,
    /// no members). A single member's problems are in <see cref="GetStatus"/>.
    /// </summary>
    GlucoseSyncStatus Status { get; }

    /// <summary>Every member of the family in the glucose API, sorted by name. Empty until the first lookup.</summary>
    IReadOnlyList<GlucoseMember> Members { get; }

    /// <summary>The members shown, in the same order: the ones switched on in the settings, or every member until the family has chosen.</summary>
    IReadOnlyList<GlucoseMember> ShownMembers { get; }

    /// <summary>How fresh one member's readings are. <see cref="GlucoseSyncStatus.Never"/> for a member that is not shown.</summary>
    GlucoseSyncStatus GetStatus(Guid memberId);

    /// <summary>One member's newest reading in memory. Check <c>GlucoseRules.IsFresh</c> before showing it as "now".</summary>
    GlucoseReading? GetLatest(Guid memberId);

    /// <summary>One member's readings from <paramref name="from"/> up to and including <paramref name="to"/>, oldest first.</summary>
    IReadOnlyList<GlucoseReading> GetReadings(Guid memberId, DateTimeOffset from, DateTimeOffset to);

    /// <summary>Reads the settings from app.db and checks the configuration. Called once at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Keeps the settings within the limits, shows them on every screen at once and saves them. A member switched off has its
    /// readings dropped from memory; a member switched on is fetched at once.
    /// </summary>
    Task SaveSettingsAsync(GlucoseSettings settings, CancellationToken cancellationToken = default);

    /// <summary>Switches one member on or off (the first choice turns "every member" into a list) and saves it like <see cref="SaveSettingsAsync"/>.</summary>
    Task SetShownAsync(Guid memberId, bool shown, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a family member in the glucose API with the member's own Dexcom login (the API checks it at Dexcom and fetches the
    /// last day of readings). The new member shows up on every screen at once, is switched on, and its readings are fetched at once.
    /// A name in use and a login Dexcom refuses are returned; offline and a refused key are thrown as <c>DexcomException</c>.
    /// The password is passed on and never kept or logged.
    /// </summary>
    Task<AddedGlucoseMember> AddMemberAsync(GlucoseMemberDraft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a family member in the glucose API – with every stored reading, which cannot be undone – and removes it from every
    /// screen and from the members shown. A member the API no longer knows counts as removed. Failures are thrown as <c>DexcomException</c>.
    /// </summary>
    Task RemoveMemberAsync(Guid memberId, CancellationToken cancellationToken = default);

    /// <summary>
    /// One round: the family's members are looked up the first time, every half hour and when asked for; then, for every member
    /// shown, the whole history the first time (and until it succeeds), otherwise the last 3 hours, or the last day every half hour.
    /// Failures are kept in <see cref="Status"/> and <see cref="GetStatus"/> and logged once a round, not thrown.
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>Asks <c>GlucoseSyncWorker</c> for a round now instead of at the next interval, with a new lookup of the members if asked.</summary>
    void RequestRefresh(bool lookUpMembers = false);

    /// <summary>Completes when <see cref="RequestRefresh"/> has been called. Used by <c>GlucoseSyncWorker</c> between rounds.</summary>
    Task WaitForRefreshRequestAsync(CancellationToken cancellationToken);
}
