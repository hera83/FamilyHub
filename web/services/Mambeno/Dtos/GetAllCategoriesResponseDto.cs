using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Mambeno.Dtos;

/// <summary>
/// JSON-array fra GET /api/v1/categories.
/// </summary>
public class GetAllCategoriesResponseDto : List<GetCategoryByIdResponseDto>
{
}
