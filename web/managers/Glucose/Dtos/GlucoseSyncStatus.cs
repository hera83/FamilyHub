namespace web.Managers.Glucose.Dtos;

/// <summary>How fresh the readings in memory are.</summary>
public sealed record GlucoseSyncStatus
{
    public static GlucoseSyncStatus Never { get; } = new();

    public DateTimeOffset? LastSuccess { get; init; }

    public DateTimeOffset? LastAttempt { get; init; }

    public GlucoseProblem Problem { get; init; }

    /// <summary>True once the whole history (90 days) has been fetched: until then time in range is not complete.</summary>
    public bool HistoryLoaded { get; init; }
}
