using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>The printer to register. Only host is required: everything else is read from the printer itself.</summary>
public sealed class RegisterPrintersRequestDto
{
    /// <summary>IP address or hostname of the printer, e.g. 192.168.1.20. Find it with a discovery.</summary>
    [JsonPropertyName("host")]
    public string Host { get; set; } = default!;

    /// <summary>Display name. Leave out to use the printer's own name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Free-text note.</summary>
    [JsonPropertyName("note")]
    public string? Note { get; set; }

}
