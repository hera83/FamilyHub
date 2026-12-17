using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Model fra OpenAPI: IngredientItemDto.
/// </summary>
public class IngredientItemDto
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
