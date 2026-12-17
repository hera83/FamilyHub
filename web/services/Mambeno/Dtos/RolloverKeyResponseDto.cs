using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra POST /api/Keys/Rollover/{id} (OpenAPI: RolloverKeysResponseDto).
/// </summary>
public class RolloverKeyResponseDto
{
    [JsonPropertyName("key")]
    public string? Key { get; set; }

    [JsonPropertyName("id")]
    public Guid? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("keyPreview")]
    public string? KeyPreview { get; set; }

    [JsonPropertyName("isActive")]
    public bool? IsActive { get; set; }

    [JsonPropertyName("contactName")]
    public string? ContactName { get; set; }

    [JsonPropertyName("contactNote")]
    public string? ContactNote { get; set; }

    [JsonPropertyName("expiresAt")]
    public DateTimeOffset? ExpiresAt { get; set; }

    [JsonPropertyName("rolledOverAt")]
    public DateTimeOffset? RolledOverAt { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTimeOffset? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTimeOffset? UpdatedAt { get; set; }

}
