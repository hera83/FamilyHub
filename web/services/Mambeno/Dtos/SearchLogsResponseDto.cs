using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra GET /api/Logs/Search (OpenAPI: SearchLogsResponseDto).
/// </summary>
public class SearchLogsResponseDto
{
    [JsonPropertyName("items")]
    public List<LogItemDto>? Items { get; set; }

    [JsonPropertyName("totalCount")]
    public int? TotalCount { get; set; }

    [JsonPropertyName("page")]
    public int? Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int? PageSize { get; set; }

}
