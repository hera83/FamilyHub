using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>A new API key.</summary>
public sealed class CreateKeysRequestDto
{
    /// <summary>Name of the key, typically the client program or person that uses it. Required, at most 200 characters.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;

    /// <summary>Contact person for the key. Optional, at most 200 characters.</summary>
    [JsonPropertyName("contactName")]
    public string? ContactName { get; set; }

    /// <summary>Free-text note about the key. Optional, at most 1000 characters.</summary>
    [JsonPropertyName("contactNote")]
    public string? ContactNote { get; set; }

    /// <summary>When the key stops working (UTC, ISO 8601). Omit for a key that never expires.</summary>
    [JsonPropertyName("expiresAt")]
    public DateTimeOffset? ExpiresAt { get; set; }

}
