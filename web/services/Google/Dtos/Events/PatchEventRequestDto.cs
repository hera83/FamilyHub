using System.Text.Json.Serialization;

namespace web.Services.Google.Dtos.Events;

/// <summary>The changes to an event. Fields left null are not sent and stay as they are in Google.</summary>
public sealed record PatchEventRequestDto
{
    public string? Summary { get; init; }

    public PatchEventTimeRequestDto? Start { get; init; }

    public PatchEventTimeRequestDto? End { get; init; }

    /// <summary>"confirmed" brings a deleted event back.</summary>
    public string? Status { get; init; }

    /// <summary>Nothing to change.</summary>
    [JsonIgnore]
    public bool IsEmpty => Summary is null && Start is null && End is null && Status is null;
}
