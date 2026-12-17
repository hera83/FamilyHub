using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til RolloverKeyAsync (POST /api/Keys/Rollover/{id}).
/// </summary>
public class RolloverKeyRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required Guid Id { get; set; }

}
