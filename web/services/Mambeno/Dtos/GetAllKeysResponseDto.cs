using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// JSON-array fra GET /api/Keys/GetAll.
/// </summary>
public class GetAllKeysResponseDto : List<GetKeyByIdResponseDto>
{
}
