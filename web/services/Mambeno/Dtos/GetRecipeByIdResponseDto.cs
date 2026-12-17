using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra GET /api/v1/recipes/{id} (OpenAPI: GetByIdRecipesResponseDto).
/// </summary>
public class GetRecipeByIdResponseDto
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("categoryId")]
    public int? CategoryId { get; set; }

    [JsonPropertyName("category")]
    public string? Category { get; set; }

    [JsonPropertyName("categoryIcon")]
    public string? CategoryIcon { get; set; }

    [JsonPropertyName("prepTimeMinutes")]
    public int? PrepTimeMinutes { get; set; }

    [JsonPropertyName("cookTimeMinutes")]
    public int? CookTimeMinutes { get; set; }

    [JsonPropertyName("totalTimeMinutes")]
    public int? TotalTimeMinutes { get; set; }

    [JsonPropertyName("servings")]
    public int? Servings { get; set; }

    /// <summary>
    /// Tilladte værdier: Let, Middel, Svær. Mambeno har ingen sværhedsgrad. API kan returnere null.
    /// </summary>
    [JsonPropertyName("difficulty")]
    public string? Difficulty { get; set; }

    [JsonPropertyName("author")]
    public string? Author { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("lastModified")]
    public DateTimeOffset? LastModified { get; set; }

    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    [JsonPropertyName("ingredients")]
    public List<IngredientDto>? Ingredients { get; set; }

    [JsonPropertyName("steps")]
    public List<string>? Steps { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("categories")]
    public List<RecipeCategoryDto>? Categories { get; set; }

    [JsonPropertyName("sourceUrl")]
    public string? SourceUrl { get; set; }

    [JsonPropertyName("originalServings")]
    public int? OriginalServings { get; set; }

    [JsonPropertyName("servingsDescription")]
    public string? ServingsDescription { get; set; }

}
