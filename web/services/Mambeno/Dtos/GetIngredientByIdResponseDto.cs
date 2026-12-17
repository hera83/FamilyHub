using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra GET /api/Ingredients/GetById/{id} (OpenAPI: GetByIdIngredientsResponseDto).
/// </summary>
public class GetIngredientByIdResponseDto
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("isStaple")]
    public bool? IsStaple { get; set; }

    [JsonPropertyName("isManual")]
    public bool? IsManual { get; set; }

    [JsonPropertyName("recipeCount")]
    public int? RecipeCount { get; set; }

}
