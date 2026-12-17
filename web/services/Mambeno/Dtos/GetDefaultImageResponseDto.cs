using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// PNG-billedets byteindhold (HTTP 200 image/png).
/// </summary>
public class GetDefaultImageResponseDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("imageBytes")]
    public required byte[] ImageBytes { get; set; }

}
