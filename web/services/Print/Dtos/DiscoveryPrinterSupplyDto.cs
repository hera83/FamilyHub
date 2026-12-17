using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>One ink cartridge, toner or drum.</summary>
public sealed class DiscoveryPrinterSupplyDto
{
    /// <summary>Name as the printer reports it, e.g. black ink.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>IPP marker type, e.g. toner, ink-cartridge or opc.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>Hex color(s), e.g. #000000.</summary>
    [JsonPropertyName("color")]
    public string? Color { get; set; }

    /// <summary>Remaining level in percent. Null when the printer doesn't report it.</summary>
    [JsonPropertyName("levelPercent")]
    public int? LevelPercent { get; set; }

}
