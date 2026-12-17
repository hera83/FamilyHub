using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra PUT /api/Ingredients/Update/{id} (OpenAPI: UpdateIngredientsResponseDto).
/// </summary>
public class UpdateIngredientResponseDto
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
