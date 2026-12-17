using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til GetIngredientByIdAsync (GET /api/Ingredients/GetById/{id}).
/// </summary>
public class GetIngredientByIdRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required int Id { get; set; }

}
