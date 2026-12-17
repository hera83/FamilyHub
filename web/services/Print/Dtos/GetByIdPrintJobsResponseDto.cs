using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>A print job and how far it has come.</summary>
public sealed class GetByIdPrintJobsResponseDto
{
    /// <summary>The job's id (GUID). Follow it with GetById (in MCP: print_jobs_get_by_id) until isFinished is true.</summary>
    [JsonPropertyName("id")]
    public Guid? Id { get; set; }

    /// <summary>Id (GUID) of the printer the job is for.</summary>
    [JsonPropertyName("printerId")]
    public Guid? PrinterId { get; set; }

    /// <summary>Display name of the printer.</summary>
    [JsonPropertyName("printerName")]
    public string? PrinterName { get; set; }

    /// <summary>Size of the PDF in bytes.</summary>
    [JsonPropertyName("documentSizeBytes")]
    public long? DocumentSizeBytes { get; set; }

    /// <summary>Number of pages in the PDF.</summary>
    [JsonPropertyName("pageCount")]
    public int? PageCount { get; set; }

    /// <summary>The selected pages, e.g. 2-9 or 1,3,5-7. Null = all pages.</summary>
    [JsonPropertyName("pages")]
    public string? Pages { get; set; }

    /// <summary>Number of pages printed per copy.</summary>
    [JsonPropertyName("pagesToPrint")]
    public int? PagesToPrint { get; set; }

    /// <summary>Number of copies.</summary>
    [JsonPropertyName("copies")]
    public int? Copies { get; set; }

    /// <summary>True = color, false = black and white.</summary>
    [JsonPropertyName("color")]
    public bool? Color { get; set; }

    /// <summary>True = both sides of the paper (flipped on the long edge).</summary>
    [JsonPropertyName("duplex")]
    public bool? Duplex { get; set; }

    /// <summary>Queued, Processing, Printing, Completed, Failed or Canceled.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>Why the job failed, why it's waiting for a retry, or what the printer is stuck on (e.g. out of paper).</summary>
    [JsonPropertyName("statusMessage")]
    public string? StatusMessage { get; set; }

    /// <summary>True once the job can no longer change (Completed, Failed or Canceled).</summary>
    [JsonPropertyName("isFinished")]
    public bool? IsFinished { get; set; }

    /// <summary>Number of attempts to send the job to the printer (at most 5).</summary>
    [JsonPropertyName("attempts")]
    public int? Attempts { get; set; }

    /// <summary>When the next attempt is made after a transient failure (UTC, ISO 8601). Null when no retry is waiting.</summary>
    [JsonPropertyName("nextAttemptAt")]
    public DateTimeOffset? NextAttemptAt { get; set; }

    /// <summary>What was sent to the printer: application/pdf or image/pwg-raster. Null until sending starts.</summary>
    [JsonPropertyName("documentFormatSent")]
    public string? DocumentFormatSent { get; set; }

    /// <summary>Job id assigned by the printer. Null until the printer accepted the job.</summary>
    [JsonPropertyName("printerJobId")]
    public int? PrinterJobId { get; set; }

    /// <summary>The job's state on the printer: pending, processing, processing-stopped, completed, canceled or aborted.</summary>
    [JsonPropertyName("printerJobState")]
    public string? PrinterJobState { get; set; }

    /// <summary>IPP job-state-reasons from the printer.</summary>
    [JsonPropertyName("printerJobStateReasons")]
    public List<string>? PrinterJobStateReasons { get; set; }

    /// <summary>Number of pages (impressions) the printer reports as printed.</summary>
    [JsonPropertyName("printerImpressionsCompleted")]
    public int? PrinterImpressionsCompleted { get; set; }

    /// <summary>Name of the API key that submitted the job, or master.</summary>
    [JsonPropertyName("submittedBy")]
    public string? SubmittedBy { get; set; }

    /// <summary>When the job was submitted (UTC, ISO 8601).</summary>
    [JsonPropertyName("createdAt")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>When the job last changed (UTC, ISO 8601).</summary>
    [JsonPropertyName("updatedAt")]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>When the print queue first started sending the job (UTC, ISO 8601).</summary>
    [JsonPropertyName("startedAt")]
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>When the printer accepted the job (UTC, ISO 8601).</summary>
    [JsonPropertyName("sentAt")]
    public DateTimeOffset? SentAt { get; set; }

    /// <summary>When the job finished (UTC, ISO 8601). Null until it has.</summary>
    [JsonPropertyName("finishedAt")]
    public DateTimeOffset? FinishedAt { get; set; }

}
