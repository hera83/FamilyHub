using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra GET /api/Health/Get (OpenAPI: GetHealthResponseDto).
/// </summary>
public class GetHealthResponseDto
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("timestampUtc")]
    public DateTimeOffset? TimestampUtc { get; set; }

    [JsonPropertyName("dataLastUpdatedUtc")]
    public DateTimeOffset? DataLastUpdatedUtc { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

}
