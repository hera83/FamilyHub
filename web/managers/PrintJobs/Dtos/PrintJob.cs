namespace web.Managers.PrintJobs.Dtos;

/// <summary>
/// A print job as the print server reports it. Times are UTC. The Danish texts (<c>job.StatusText</c>, <c>job.Problem</c>) are in
/// <c>Rules/PrintJobRules</c>.
/// </summary>
public sealed record PrintJob
{
    public Guid Id { get; init; }

    /// <summary>The printer's id (GUID) on the print server.</summary>
    public Guid PrinterId { get; init; }

    public string PrinterName { get; init; } = string.Empty;

    public PrintJobStatus Status { get; init; }

    /// <summary>True once the job can no longer change (Completed, Failed or Canceled).</summary>
    public bool IsFinished { get; init; }

    /// <summary>The print server's own explanation: English, for the log. Screens show <c>job.Problem</c> instead.</summary>
    public string? StatusMessage { get; init; }

    /// <summary>Pages in the PDF.</summary>
    public int PageCount { get; init; }

    /// <summary>Pages printed per copy.</summary>
    public int PagesToPrint { get; init; }

    /// <summary>The chosen pages ("2-9"), or null for all.</summary>
    public string? Pages { get; init; }

    public int Copies { get; init; } = 1;

    public bool Color { get; init; }

    public bool Duplex { get; init; }

    /// <summary>How many times the print server has tried to reach the printer.</summary>
    public int Attempts { get; init; }

    public DateTimeOffset? NextAttemptAt { get; init; }

    /// <summary>The printer's own job state (IPP), e.g. "processing" or "processing-stopped".</summary>
    public string? PrinterJobState { get; init; }

    public IReadOnlyList<string> PrinterJobStateReasons { get; init; } = [];

    /// <summary>Sides printed so far, if the printer tells.</summary>
    public int? ImpressionsCompleted { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }

    public DateTimeOffset? FinishedAt { get; init; }
}
