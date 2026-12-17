using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>The job the printer created for the test page.</summary>
public sealed class PrintTestPagePrintersResponseDto
{
    /// <summary>The printer's id (GUID).</summary>
    [JsonPropertyName("printerId")]
    public Guid? PrinterId { get; set; }

    /// <summary>The printer's display name.</summary>
    [JsonPropertyName("printerName")]
    public string? PrinterName { get; set; }

    /// <summary>Job id assigned by the printer. Null if it didn't return one.</summary>
    [JsonPropertyName("jobId")]
    public int? JobId { get; set; }

    /// <summary>The job's URI on the printer.</summary>
    [JsonPropertyName("jobUri")]
    public string? JobUri { get; set; }

    /// <summary>pending, processing, completed, ... as reported right after the job was accepted.</summary>
    [JsonPropertyName("jobState")]
    public string? JobState { get; set; }

    /// <summary>IPP job-state-reasons right after the job was accepted.</summary>
    [JsonPropertyName("jobStateReasons")]
    public List<string>? JobStateReasons { get; set; }

    /// <summary>IPP status code of the request, e.g. 0x0000 (successful-ok).</summary>
    [JsonPropertyName("ippStatusCode")]
    public string? IppStatusCode { get; set; }

    /// <summary>IPP status message, if any.</summary>
    [JsonPropertyName("ippStatusMessage")]
    public string? IppStatusMessage { get; set; }

}
