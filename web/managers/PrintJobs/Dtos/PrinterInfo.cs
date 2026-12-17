namespace web.Managers.PrintJobs.Dtos;

/// <summary>A printer on the print server, as the health check saw it just now. What needs attention: <c>printer.Problem</c> (Rules).</summary>
public sealed record PrinterInfo
{
    /// <summary>The printer's id (GUID) on the print server, as <c>Print:PrinterId</c> takes it.</summary>
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    /// <summary>The printer answered within a few seconds.</summary>
    public bool IsOnline { get; init; }

    /// <summary>"idle", "processing" or "stopped". Null when offline.</summary>
    public string? State { get; init; }

    /// <summary>IPP keywords, e.g. "media-empty-error", "marker-supply-low-warning".</summary>
    public IReadOnlyList<string> StateReasons { get; init; } = [];

    public bool? IsAcceptingJobs { get; init; }

    /// <summary>Why it counts as offline: English, for the log.</summary>
    public string? Error { get; init; }

    /// <summary>Online, not stopped, and accepting jobs. A job sent to a printer that cannot print waits in the queue.</summary>
    public bool IsReady => IsOnline && IsAcceptingJobs != false && !string.Equals(State, "stopped", StringComparison.OrdinalIgnoreCase);
}
