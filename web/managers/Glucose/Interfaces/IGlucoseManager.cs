using web.Managers.Glucose.Dtos;

namespace web.Managers.Glucose.Interfaces;

/// <summary>
/// The glucose readings for every screen (singleton): one copy in memory (90 days ≈ 26,000 readings), kept fresh by
/// <c>GlucoseSyncWorker</c> once a minute, so ten open screens still make one call a minute. The readings are health data: they
/// are never stored or logged and are fetched again after a restart. Also owns the family's settings (target range and graph) in app.db.
/// </summary>
public interface IGlucoseManager
{
    /// <summary>Raised after anything changed (readings, status, settings). May come from any thread: use <c>InvokeAsync</c>.</summary>
    event Action? Changed;

    /// <summary>The glucose API's key and address are in place. Checked at start-up and at every refresh.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// The family member whose readings are shown (the only member, or the one in <c>Dexcom:MemberName</c>), or null until one is
    /// found. Shown on the settings page. Changing member drops the readings in memory.
    /// </summary>
    string? MemberName { get; }

    GlucoseSettings Settings { get; }

    GlucoseSyncStatus Status { get; }

    /// <summary>The newest reading in memory. Check <c>GlucoseRules.IsFresh</c> before showing it as "now".</summary>
    GlucoseReading? Latest { get; }

    /// <summary>True once the first readings have arrived (the page shows a skeleton until then).</summary>
    bool HasData { get; }

    /// <summary>The readings from <paramref name="from"/> up to and including <paramref name="to"/>, oldest first.</summary>
    IReadOnlyList<GlucoseReading> GetReadings(DateTimeOffset from, DateTimeOffset to);

    /// <summary>Reads the settings from app.db and checks the configuration. Called once at start-up.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Keeps the settings within the limits, shows them on every screen at once and saves them.</summary>
    Task SaveSettingsAsync(GlucoseSettings settings, CancellationToken cancellationToken = default);

    /// <summary>
    /// One round: the family's members are looked up the first time and every half hour, then the whole history the first time
    /// (and until it succeeds), otherwise the last 3 hours, or the last day every half hour.
    /// Failures are kept in <see cref="Status"/> and logged once, not thrown.
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
