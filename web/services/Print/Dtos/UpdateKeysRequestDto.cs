using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>All fields of an API key. Overwrites every field, so send the current values for fields that shouldn't change.</summary>
public sealed class UpdateKeysRequestDto
{
    /// <summary>Påkrævet sti-parameter. Sendes i URL, ikke i JSON-body.</summary>
    [JsonIgnore]
    public Guid Id { get; set; }

    /// <summary>Name of the key. Required, at most 200 characters.</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = default!;

    /// <summary>Contact person for the key. At most 200 characters. Null removes it.</summary>
    [JsonPropertyName("contactName")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? ContactName { get; set; }

    /// <summary>Free-text note about the key. At most 1000 characters. Null removes it.</summary>
    [JsonPropertyName("contactNote")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? ContactNote { get; set; }

    /// <summary>When the key stops working (UTC, ISO 8601). Null means it never expires.</summary>
    [JsonPropertyName("expiresAt")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>False deactivates the key immediately, in both the API and MCP. Default true.</summary>
    [JsonPropertyName("isActive")]
    public bool? IsActive { get; set; }

}
