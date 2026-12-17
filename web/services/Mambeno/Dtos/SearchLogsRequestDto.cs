using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til SearchLogsAsync (GET /api/Logs/Search).
/// </summary>
public class SearchLogsRequestDto
{
    [JsonPropertyName("level")]
    public string? Level { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("fromUtc")]
    public DateTimeOffset? FromUtc { get; set; }

    [JsonPropertyName("toUtc")]
    public DateTimeOffset? ToUtc { get; set; }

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
