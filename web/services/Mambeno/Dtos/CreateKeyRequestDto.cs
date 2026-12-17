using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til CreateKeyAsync (POST /api/Keys/Create).
/// </summary>
public class CreateKeyRequestDto
{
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

}
