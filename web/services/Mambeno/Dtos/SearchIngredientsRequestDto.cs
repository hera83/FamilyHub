using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til SearchIngredientsAsync (GET /api/Ingredients/Search).
/// </summary>
public class SearchIngredientsRequestDto
{
    [JsonPropertyName("search")]
    public string? Search { get; set; }

    [JsonPropertyName("isStaple")]
    public bool? IsStaple { get; set; }

    [JsonPropertyName("isManual")]
    public bool? IsManual { get; set; }

    /// <summary>
    /// Minimum 1. Maksimum 2147483647.
    /// </summary>
    [JsonPropertyName("page")]
    public int? Page { get; set; }

    /// <summary>
    /// Minimum 1. Maksimum 500.
    /// </summary>
    [JsonPropertyName("pageSize")]
    public int? PageSize { get; set; }

}
