using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>One page of log entries, newest first.</summary>
public sealed class SearchLogsResponseDto
{
    /// <summary>The entries on this page, newest first.</summary>
    [JsonPropertyName("items")]
    public List<LogItemDto>? Items { get; set; }

    /// <summary>Number of entries that match the filters in total.</summary>
    [JsonPropertyName("totalCount")]
    public int? TotalCount { get; set; }

    /// <summary>This page's number, starting at 1.</summary>
    [JsonPropertyName("page")]
    public int? Page { get; set; }

    /// <summary>Entries per page.</summary>
    [JsonPropertyName("pageSize")]
    public int? PageSize { get; set; }

}
