using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til GetKeyByIdAsync (GET /api/Keys/GetById/{id}).
/// </summary>
public class GetKeyByIdRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required Guid Id { get; set; }

}
