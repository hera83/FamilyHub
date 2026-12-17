using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>How to search. Every field is optional.</summary>
public sealed class StartDiscoveryRequestDto
{
    /// <summary>How long to listen for mDNS answers, in seconds (1-30). Default 3.</summary>
    [JsonPropertyName("timeoutSeconds")]
    public int? TimeoutSeconds { get; set; }

    /// <summary>Also probe every address on the server's local subnet(s) (/16 or smaller) for IPP port 631. Finds printers that don't advertise via mDNS, but a /16 takes about 2 minutes. Default false.</summary>
    [JsonPropertyName("scanSubnet")]
    public bool? ScanSubnet { get; set; }

    /// <summary>Include printers that aren't HP. Default false.</summary>
    [JsonPropertyName("includeNonHp")]
    public bool? IncludeNonHp { get; set; }

}
