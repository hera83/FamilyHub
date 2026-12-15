namespace web.Managers.PrintJobs.Dtos;

/// <summary>A print job's life: Queued → Processing → Printing → Completed / Failed / Canceled.</summary>
public enum PrintJobStatus
{
    /// <summary>Waiting in the print server's queue (also while waiting to try an unreachable printer again).</summary>
    Queued,

    /// <summary>Being converted and sent to the printer.</summary>
    Processing,

    /// <summary>The printer has it and is printing.</summary>
    Printing,

    Completed,
    Failed,
    Canceled,
}
