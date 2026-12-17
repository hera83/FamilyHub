using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>Input til GET /api/Printers/GetAll.</summary>
public sealed class GetAllPrintersRequestDto
{
    /// <summary>true = only active printers, false = only deactivated printers. Leave out to get all.</summary>
    [JsonIgnore] // Anvendes i URL eller query – aldrig i JSON-body.
    public bool? IsActive { get; set; }

}
