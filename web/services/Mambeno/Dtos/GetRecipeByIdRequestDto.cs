using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til GetRecipeByIdAsync (GET /api/v1/recipes/{id}).
/// </summary>
public class GetRecipeByIdRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required int Id { get; set; }

    /// <summary>
    /// Minimum 1. Maksimum 100.
    /// </summary>
    [JsonPropertyName("servings")]
    public int? Servings { get; set; }

}
