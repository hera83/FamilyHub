using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til SearchRecipesAsync (GET /api/v1/recipes).
/// </summary>
public class SearchRecipesRequestDto
{
    [JsonPropertyName("search")]
    public string? Search { get; set; }

    [JsonPropertyName("category")]
    public string? Category { get; set; }

    [JsonPropertyName("categoryId")]
    public int? CategoryId { get; set; }

    /// <summary>
    /// Tilladte værdier: Let, Middel, Svær. Mambeno har ingen sværhedsgrad.
    /// </summary>
    [JsonPropertyName("difficulty")]
    public string? Difficulty { get; set; }

    [JsonPropertyName("maxTotalMinutes")]
    public int? MaxTotalMinutes { get; set; }

    [JsonPropertyName("ingredient")]
    public List<string>? Ingredient { get; set; }

    [JsonPropertyName("modifiedSince")]
    public DateTimeOffset? ModifiedSince { get; set; }

    /// <summary>
    /// Tilladte værdier: Title, LastModified, TotalTime.
    /// </summary>
    [JsonPropertyName("sort")]
    public string? Sort { get; set; }

    [JsonPropertyName("page")]
    public int? Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int? PageSize { get; set; }

    /// <summary>
    /// Minimum 1. Maksimum 100.
    /// </summary>
    [JsonPropertyName("servings")]
    public int? Servings { get; set; }

}
