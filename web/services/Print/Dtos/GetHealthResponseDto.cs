using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>The server's status and whether the registered printers can be reached.</summary>
public sealed class GetHealthResponseDto
{
    /// <summary>Healthy when at least one active printer is online, otherwise Unhealthy.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>The server's current time (UTC, ISO 8601).</summary>
    [JsonPropertyName("timestampUtc")]
    public DateTimeOffset? TimestampUtc { get; set; }

    /// <summary>Number of active printers that answered.</summary>
    [JsonPropertyName("printersOnline")]
    public int? PrintersOnline { get; set; }

    /// <summary>Number of active registered printers.</summary>
    [JsonPropertyName("printersTotal")]
    public int? PrintersTotal { get; set; }

    /// <summary>Every active registered printer and whether it can be reached right now.</summary>
    [JsonPropertyName("printers")]
    public List<PrinterHealthDto>? Printers { get; set; }

}
