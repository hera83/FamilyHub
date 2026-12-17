using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra GET /api/v1/recipes (OpenAPI: SearchRecipesResponseDto).
/// </summary>
public class SearchRecipesResponseDto
{
    [JsonPropertyName("items")]
    public List<RecipeItemDto>? Items { get; set; }

    [JsonPropertyName("totalCount")]
    public int? TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int? Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int? PageSize { get; set; }

    [JsonPropertyName("totalPages")]
    public int? TotalPages { get; set; }

}
