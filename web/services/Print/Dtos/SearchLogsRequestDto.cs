using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>Input til GET /api/Logs/Search.</summary>
public sealed class SearchLogsRequestDto
{
    /// <summary>Exact Serilog level: Verbose, Debug, Information, Warning, Error or Fatal.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public string? Level { get; set; }

    /// <summary>Substring to find in the rendered log message.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public string? Text { get; set; }

    /// <summary>Only entries at or after this time (UTC, ISO 8601).</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public DateTimeOffset? FromUtc { get; set; }

    /// <summary>Only entries before this time (UTC, ISO 8601).</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public DateTimeOffset? ToUtc { get; set; }

    /// <summary>Page number, starting at 1. Default 1.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public int? Page { get; set; }

    /// <summary>Entries per page, 1-500. Default 50.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public int? PageSize { get; set; }

}
