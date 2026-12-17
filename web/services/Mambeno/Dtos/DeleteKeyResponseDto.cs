using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// Response fra DELETE /api/Keys/Delete/{id}; HTTP 204 uden body.
/// </summary>
public class DeleteKeyResponseDto
{
    // Endpointet har ingen felter i denne DTO.
}
