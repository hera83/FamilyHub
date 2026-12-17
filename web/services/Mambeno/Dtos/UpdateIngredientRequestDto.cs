using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til UpdateIngredientAsync (PUT /api/Ingredients/Update/{id}).
/// </summary>
public class UpdateIngredientRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required int Id { get; set; }

    [JsonPropertyName("isStaple")]
    public bool? IsStaple { get; set; }

}
