using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>The API key including its new raw value in key. The raw key is shown only this once.</summary>
public sealed class RolloverKeysResponseDto
{
    /// <summary>The raw API key to send in the x-api-key header. Shown only this once; it can't be retrieved again.</summary>
    [JsonPropertyName("key")]
    public string? Key { get; set; }

    /// <summary>The key's id (GUID).</summary>
    [JsonPropertyName("id")]
    public Guid? Id { get; set; }

    /// <summary>Name of the key, typically the client program or person that uses it.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The first 12 characters of the raw key followed by '…', to recognize it.</summary>
    [JsonPropertyName("keyPreview")]
    public string? KeyPreview { get; set; }

    /// <summary>False means the key is deactivated and is rejected immediately, in both the API and MCP.</summary>
    [JsonPropertyName("isActive")]
    public bool? IsActive { get; set; }

    /// <summary>Contact person for the key, if any.</summary>
    [JsonPropertyName("contactName")]
    public string? ContactName { get; set; }

    /// <summary>Free-text note about the key, if any.</summary>
    [JsonPropertyName("contactNote")]
    public string? ContactNote { get; set; }

    /// <summary>When the key stops working (UTC, ISO 8601). Null means it never expires.</summary>
    [JsonPropertyName("expiresAt")]
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>When the key was last rolled over to a new value (UTC, ISO 8601). Null if never.</summary>
    [JsonPropertyName("rolledOverAt")]
    public DateTimeOffset? RolledOverAt { get; set; }

    /// <summary>When the key was created (UTC, ISO 8601).</summary>
    [JsonPropertyName("createdAt")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>When the key was last changed (UTC, ISO 8601).</summary>
    [JsonPropertyName("updatedAt")]
    public DateTimeOffset? UpdatedAt { get; set; }

}
