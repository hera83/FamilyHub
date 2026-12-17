using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Model fra OpenAPI: RecipeCategoryDto.
/// </summary>
public class RecipeCategoryDto
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

}
