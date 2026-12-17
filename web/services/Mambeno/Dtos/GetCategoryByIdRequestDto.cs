using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til GetCategoryByIdAsync (GET /api/v1/categories/{id}).
/// </summary>
public class GetCategoryByIdRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required int Id { get; set; }

}
