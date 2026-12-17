using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>Input til GET /api/PrintJobs/GetAll.</summary>
public sealed class GetAllPrintJobsRequestDto
{
    /// <summary>Only jobs for this printer (GUID). Leave out to get jobs for every printer.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public Guid? PrinterId { get; set; }

    /// <summary>Only jobs with this status: Queued, Processing, Printing, Completed, Failed or Canceled. Leave out to get all.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public string? Status { get; set; }

    /// <summary>Page number, starting at 1. Default 1.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public int? Page { get; set; }

    /// <summary>Jobs per page (1-500). Default 50.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public int? PageSize { get; set; }

}
