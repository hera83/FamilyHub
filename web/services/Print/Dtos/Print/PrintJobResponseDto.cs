namespace web.Services.Print.Dtos.Print;

/// <summary>A print job as the print server reports it. Times are UTC, with or without "Z".</summary>
public sealed record PrintJobResponseDto
{
    public Guid Id { get; init; }

    public int PrinterId { get; init; }

    public string? PrinterName { get; init; }

    public int PageCount { get; init; }

    public string? Pages { get; init; }

    public int PagesToPrint { get; init; }

    public int Copies { get; init; }

    public bool Color { get; init; }

    public bool Duplex { get; init; }

    /// <summary>"Queued", "Processing", "Printing", "Completed", "Failed" or "Canceled".</summary>
    public string? Status { get; init; }

    /// <summary>The print server's own explanation (English).</summary>
    public string? StatusMessage { get; init; }

    public bool IsFinished { get; init; }

    public int Attempts { get; init; }

    public DateTime? NextAttemptAt { get; init; }

    /// <summary>The printer's own job state (IPP), e.g. "processing-stopped".</summary>
    public string? PrinterJobState { get; init; }

    public List<string?>? PrinterJobStateReasons { get; init; }

    public int? PrinterImpressionsCompleted { get; init; }

    public DateTime? CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public DateTime? FinishedAt { get; init; }
}
