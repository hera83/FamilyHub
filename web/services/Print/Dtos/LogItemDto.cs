using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace web.Services.Print.Dtos;

/// <summary>One log entry.</summary>
public sealed class LogItemDto
{
    /// <summary>The entry's id. Higher is newer.</summary>
    [JsonPropertyName("id")]
    public long? Id { get; set; }

    /// <summary>When the entry was written (UTC, ISO 8601).</summary>
    [JsonPropertyName("timestampUtc")]
    public DateTimeOffset? TimestampUtc { get; set; }

    /// <summary>Serilog level, e.g. Information, Warning or Error.</summary>
    [JsonPropertyName("level")]
    public string? Level { get; set; }

    /// <summary>The rendered log message.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    /// <summary>The exception including stack trace, if the entry has one.</summary>
    [JsonPropertyName("exception")]
    public string? Exception { get; set; }

    /// <summary>The entry's structured properties as JSON, if any.</summary>
    [JsonPropertyName("properties")]
    public string? Properties { get; set; }

}
