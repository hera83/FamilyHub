using System.Text.Json;
using System.Text.Json.Serialization;
namespace web.Services.OpenAIService.Dtos;

public sealed record ResponsesRequest : ModelRequest
{
    public object? Input { get; init; }
    public string? Instructions { get; init; }
    public string? PreviousResponseId { get; init; }
    public object? Conversation { get; init; }
    public int? MaxOutputTokens { get; init; }
    public double? Temperature { get; init; }
    public double? TopP { get; init; }
    public object? Tools { get; init; }
    public object? ToolChoice { get; init; }
    public bool? ParallelToolCalls { get; init; }
    public object? Reasoning { get; init; }
    public object? Text { get; init; }
    public string[]? Include { get; init; }
    public string? Truncation { get; init; }
    public bool? Store { get; init; }
    public bool? Background { get; init; }
    public string? ServiceTier { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
    public bool? Stream { get; init; }
}

public sealed record ResponsesOutputItem : OpenAIObject
{
    public string? Id { get; init; }
    public string? Type { get; init; }
    public string? Role { get; init; }
    public string? Status { get; init; }
    public string? CallId { get; init; }
    public string? Name { get; init; }
    public string? Arguments { get; init; }
    public JsonElement? Content { get; init; }
}
public sealed record ResponsesResponse : OpenAIObject
{
    public string? Id { get; init; }
    public string? Model { get; init; }
    public string? Status { get; init; }
    public List<ResponsesOutputItem> Output { get; init; } = [];
    public UsageDto? Usage { get; init; }
    public JsonElement? Error { get; init; }
    public JsonElement? IncompleteDetails { get; init; }

    [JsonIgnore] public string OutputText
    {
        get
        {
            var segments = new List<string>();
            foreach (var item in Output)
            {
                if (item.Type != "message" || item.Content is not { ValueKind: JsonValueKind.Array } content)
                    continue;
                foreach (var part in content.EnumerateArray())
                    if (part.ValueKind == JsonValueKind.Object &&
                        part.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String &&
                        type.GetString() == "output_text" && part.TryGetProperty("text", out var text) &&
                        text.ValueKind == JsonValueKind.String)
                        segments.Add(text.GetString()!);
            }
            return string.Concat(segments);
        }
    }
}

public sealed record ResponsesStreamEvent : OpenAIObject
{
    public string? Type { get; init; }
    public string? Delta { get; init; }
    public int? SequenceNumber { get; init; }
    public int? OutputIndex { get; init; }
    public int? ContentIndex { get; init; }
    public string? ItemId { get; init; }
    public ResponsesResponse? Response { get; init; }
    public ResponsesOutputItem? Item { get; init; }
    public string? Code { get; init; }
    public string? Message { get; init; }
}
