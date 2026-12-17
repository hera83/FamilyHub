using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>One page of print jobs, newest first.</summary>
public sealed class GetAllPrintJobsResponseDto
{
    /// <summary>The jobs on this page.</summary>
    [JsonPropertyName("items")]
    public List<PrintJobItemDto>? Items { get; set; }

    /// <summary>Number of jobs that match the filters, across all pages.</summary>
    [JsonPropertyName("totalCount")]
    public int? TotalCount { get; set; }

    /// <summary>This page's number.</summary>
    [JsonPropertyName("page")]
    public int? Page { get; set; }

    /// <summary>Jobs per page.</summary>
    [JsonPropertyName("pageSize")]
    public int? PageSize { get; set; }

}
