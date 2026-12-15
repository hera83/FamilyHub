using System.Text.Json.Serialization;

namespace web.Services.Google.Dtos.Events;

/// <summary>
/// A changed start or end. Both fields are always sent, so switching between all-day and timed clears the other kind
/// (null removes a field in a patch).
/// </summary>
public sealed record PatchEventTimeRequestDto
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Date { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? DateTime { get; init; }
}
