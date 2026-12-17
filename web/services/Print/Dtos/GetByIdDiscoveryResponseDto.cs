using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>A background search of the local network for printers: its progress, and the printers found once it's completed.</summary>
public sealed class GetByIdDiscoveryResponseDto
{
    /// <summary>The discovery's id (GUID). Follow it with GetById (in MCP: discovery_get_by_id) until isFinished is true.</summary>
    [JsonPropertyName("id")]
    public Guid? Id { get; set; }

    /// <summary>Queued, Running, Completed or Failed.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>True once printers (or error) is final.</summary>
    [JsonPropertyName("isFinished")]
    public bool? IsFinished { get; set; }

    /// <summary>What the discovery is doing right now: mdns, subnet-scan or inspecting. Null before it starts.</summary>
    [JsonPropertyName("phase")]
    public string? Phase { get; set; }

    /// <summary>Subnet scan: number of addresses to probe for IPP port 631.</summary>
    [JsonPropertyName("hostsToProbe")]
    public int? HostsToProbe { get; set; }

    /// <summary>Subnet scan: number of addresses probed so far.</summary>
    [JsonPropertyName("hostsProbed")]
    public int? HostsProbed { get; set; }

    /// <summary>Number of devices found (via mDNS or the subnet scan) that are being queried over IPP.</summary>
    [JsonPropertyName("devicesToInspect")]
    public int? DevicesToInspect { get; set; }

    /// <summary>Number of devices queried so far.</summary>
    [JsonPropertyName("devicesInspected")]
    public int? DevicesInspected { get; set; }

    /// <summary>When the discovery was started (UTC, ISO 8601).</summary>
    [JsonPropertyName("createdAt")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>When the discovery began running (UTC, ISO 8601). Null while it's queued.</summary>
    [JsonPropertyName("startedAt")]
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>When the discovery finished (UTC, ISO 8601). Null until it has.</summary>
    [JsonPropertyName("completedAt")]
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>Why the discovery failed. Null unless status is Failed.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }

    /// <summary>The printers found. Empty until status is Completed.</summary>
    [JsonPropertyName("printers")]
    public List<DiscoveryPrinterDto>? Printers { get; set; }

}
