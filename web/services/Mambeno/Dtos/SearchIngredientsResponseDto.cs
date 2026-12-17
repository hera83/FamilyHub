using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra GET /api/Ingredients/Search (OpenAPI: SearchIngredientsResponseDto).
/// </summary>
public class SearchIngredientsResponseDto
{
    [JsonPropertyName("items")]
    public List<IngredientItemDto>? Items { get; set; }

    [JsonPropertyName("totalCount")]
    public int? TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int? Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int? PageSize { get; set; }

}
