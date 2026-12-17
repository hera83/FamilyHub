using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>One printer's reachability.</summary>
public sealed class PrinterHealthDto
{
    /// <summary>The printer's id (GUID).</summary>
    [JsonPropertyName("id")]
    public Guid? Id { get; set; }

    /// <summary>The printer's display name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>True when the printer answered a status query within 3 seconds.</summary>
    [JsonPropertyName("isOnline")]
    public bool? IsOnline { get; set; }

    /// <summary>idle, processing or stopped, as reported by the printer. Null when it's offline.</summary>
    [JsonPropertyName("state")]
    public string? State { get; set; }

    /// <summary>IPP printer-state-reasons, e.g. media-empty or toner-low. Empty when offline.</summary>
    [JsonPropertyName("stateReasons")]
    public List<string>? StateReasons { get; set; }

    /// <summary>Whether the printer accepts new jobs. Null when it's offline or doesn't say.</summary>
    [JsonPropertyName("isAcceptingJobs")]
    public bool? IsAcceptingJobs { get; set; }

    /// <summary>Why the printer counts as offline. Null when it's online.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }

}
