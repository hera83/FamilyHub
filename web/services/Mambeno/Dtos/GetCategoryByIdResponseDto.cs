using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra GET /api/v1/categories/{id} (OpenAPI: GetByIdCategoriesResponseDto).
/// </summary>
public class GetCategoryByIdResponseDto
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("recipeCount")]
    public int? RecipeCount { get; set; }

    [JsonPropertyName("parentId")]
    public int? ParentId { get; set; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

}
