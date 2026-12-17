using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Input til DeleteKeyAsync (DELETE /api/Keys/Delete/{id}).
/// </summary>
public class DeleteKeyRequestDto
{
    /// <summary>
    /// Påkrævet ifølge OpenAPI.
    /// </summary>
    [JsonPropertyName("id")]
    public required Guid Id { get; set; }

}
