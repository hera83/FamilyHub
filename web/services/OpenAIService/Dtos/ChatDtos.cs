using System.Text.Json;
using System.Text.Json.Serialization;

namespace web.Services.OpenAIService.Dtos;

public sealed record ChatMessage : OpenAIObject
{
    public string? Role { get; init; }
    // Text, an array of multimodal content parts, or null when the assistant calls a tool.
    public object? Content { get; init; }
    public string? Name { get; init; }
    public string? ToolCallId { get; init; }
    public List<ToolCallDto>? ToolCalls { get; init; }
    public string? Refusal { get; init; }
    public string? ReasoningContent { get; init; }
    public string? Reasoning { get; init; }
    [JsonIgnore] public string? Text => OpenAIJson.AsText(Content);

    public static ChatMessage System(string text) => new() { Role = "system", Content = text };
    public static ChatMessage Developer(string text) => new() { Role = "developer", Content = text };
    public static ChatMessage User(string text) => new() { Role = "user", Content = text };
    public static ChatMessage Assistant(string text) => new() { Role = "assistant", Content = text };
    public static ChatMessage Tool(string id, string text) => new() { Role = "tool", ToolCallId = id, Content = text };
    public static ChatMessage Vision(string text, string url, string? detail = null) =>
        new() { Role = "user", Content = new ContentPart[] { ContentPart.FromText(text), ContentPart.FromImage(url, detail) } };
}

public sealed record ContentPart : OpenAIObject
{
    public string Type { get; init; } = "";
    public string? Text { get; init; }
    public ImageUrlDto? ImageUrl { get; init; }
    public object? InputAudio { get; init; }
    public object? File { get; init; }
    public static ContentPart FromText(string text) => new() { Type = "text", Text = text };
    public static ContentPart FromImage(string url, string? detail = null) =>
        new() { Type = "image_url", ImageUrl = new() { Url = url, Detail = detail } };
}
public sealed record ImageUrlDto : OpenAIObject
{
    public string Url { get; init; } = "";
    public string? Detail { get; init; }
}

public sealed record FunctionDefinition : OpenAIObject
{
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public object? Parameters { get; init; }
    public bool? Strict { get; init; }
}
public sealed record ToolDefinition : OpenAIObject
{
    public string Type { get; init; } = "function";
    public FunctionDefinition? Function { get; init; }
}
public sealed record FunctionCallDto : OpenAIObject
{
    public string? Name { get; init; }
    public string? Arguments { get; init; }
}
public sealed record ToolCallDto : OpenAIObject
{
    public int? Index { get; init; }
    public string? Id { get; init; }
    public string? Type { get; init; }
    public FunctionCallDto? Function { get; init; }
}
public sealed record ResponseFormatDto : OpenAIObject
{
    public string Type { get; init; } = "json_object";
    public JsonSchemaDto? JsonSchema { get; init; }
}
public sealed record JsonSchemaDto : OpenAIObject
{
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public object? Schema { get; init; }
    public bool? Strict { get; init; }
}
public sealed record StreamOptionsDto : OpenAIObject
{
    public bool? IncludeUsage { get; init; }
}
public sealed record ChatRequest : ModelRequest
{
    public IReadOnlyList<ChatMessage> Messages { get; init; } = [];
    public double? Temperature { get; init; }
    public double? TopP { get; init; }
    public int? MaxTokens { get; init; }
    public int? MaxCompletionTokens { get; init; }
    public int? N { get; init; }
    public object? Stop { get; init; }
    public int? Seed { get; init; }
    public double? PresencePenalty { get; init; }
    public double? FrequencyPenalty { get; init; }
    public Dictionary<string, int>? LogitBias { get; init; }
    public bool? Logprobs { get; init; }
    public int? TopLogprobs { get; init; }
    public string? User { get; init; }
    public string? ReasoningEffort { get; init; }
    public string? ServiceTier { get; init; }
    public IReadOnlyList<ToolDefinition>? Tools { get; init; }
    public object? ToolChoice { get; init; }
    public bool? ParallelToolCalls { get; init; }
    public ResponseFormatDto? ResponseFormat { get; init; }
    public StreamOptionsDto? StreamOptions { get; init; }
    public string[]? Modalities { get; init; }
    public object? Audio { get; init; }
    public bool? Store { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
    public bool? Stream { get; init; }
}
public sealed record ChatChoice : OpenAIObject
{
    public int? Index { get; init; }
    public ChatMessage? Message { get; init; }
    public ChatMessage? Delta { get; init; }
    public string? FinishReason { get; init; }
    public JsonElement? Logprobs { get; init; }
}
/// <summary>Also represents a streaming chunk; streaming choices use Delta instead of Message.</summary>
public sealed record ChatResponse : OpenAIObject
{
    public string? Id { get; init; }
    public string? Object { get; init; }
    public string? Model { get; init; }
    public long? Created { get; init; }
    public List<ChatChoice> Choices { get; init; } = [];
    public UsageDto? Usage { get; init; }
    public string? SystemFingerprint { get; init; }
    [JsonIgnore] public string? Text => Choices.FirstOrDefault()?.Message?.Text;
}
public sealed record CompletionRequest : ModelRequest
{
    public object Prompt { get; init; } = "";
    public double? Temperature { get; init; }
    public double? TopP { get; init; }
    public int? MaxTokens { get; init; }
    public int? N { get; init; }
    public object? Stop { get; init; }
    public bool? Echo { get; init; }
    public string? Suffix { get; init; }
    public bool? Stream { get; init; }
}
public sealed record CompletionChoice : OpenAIObject
{
    public int? Index { get; init; }
    public string? Text { get; init; }
    public string? FinishReason { get; init; }
}
public sealed record CompletionResponse : OpenAIObject
{
    public string? Id { get; init; }
    public string? Model { get; init; }
    public List<CompletionChoice> Choices { get; init; } = [];
    public UsageDto? Usage { get; init; }
}
