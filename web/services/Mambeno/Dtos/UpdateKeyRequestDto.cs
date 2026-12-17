using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til UpdateKeyAsync (PUT /api/Keys/Update/{id}).
/// </summary>
public class UpdateKeyRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required Guid Id { get; set; }

    /// <summary>
    /// Påkrævet ifølge OpenAPI. Maks. 200 tegn.
    /// </summary>
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    /// <summary>
    /// Maks. 200 tegn.
    /// </summary>
    [JsonPropertyName("contactName")]
    public string? ContactName { get; set; }

    /// <summary>
    /// Maks. 1000 tegn.
    /// </summary>
    [JsonPropertyName("contactNote")]
    public string? ContactNote { get; set; }

    [JsonPropertyName("expiresAt")]
    public DateTimeOffset? ExpiresAt { get; set; }

    [JsonPropertyName("isActive")]
    public bool? IsActive { get; set; }

}
