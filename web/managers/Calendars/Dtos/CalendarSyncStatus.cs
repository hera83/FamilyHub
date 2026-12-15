namespace web.Managers.Calendars.Dtos;

/// <summary>How fresh the calendar is. Shown with an InfoBox, never with toasts.</summary>
public sealed record CalendarSyncStatus
{
    public static CalendarSyncStatus Never { get; } = new();

    public DateTimeOffset? LastSuccess { get; init; }

    public DateTimeOffset? LastAttempt { get; init; }

    public SyncProblem Problem { get; init; }

    public bool IsSyncing { get; init; }
}
