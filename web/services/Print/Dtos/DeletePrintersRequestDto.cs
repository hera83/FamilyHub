using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>Input til DELETE /api/Printers/Delete/{id}.</summary>
public sealed class DeletePrintersRequestDto
{
    /// <summary>Parameter til path.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public Guid Id { get; set; }

}
