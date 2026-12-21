using System.Text.Json;
namespace web.Services.OpenAIService.Dtos;

public sealed record FileDto : OpenAIObject
{
    public string Id { get; init; } = "";
    public string? Filename { get; init; }
    public long? Bytes { get; init; }
    public long? CreatedAt { get; init; }
    public long? ExpiresAt { get; init; }
    public string? Purpose { get; init; }
    public string? Status { get; init; }
}
public sealed record BatchRequest : OpenAIObject
{
    public string InputFileId { get; init; } = "";
    public string Endpoint { get; init; } = "/v1/chat/completions";
    public string CompletionWindow { get; init; } = "24h";
    public Dictionary<string, string>? Metadata { get; init; }
}
public sealed record BatchDto : OpenAIObject
{
    public string Id { get; init; } = "";
    public string? Status { get; init; }
    public string? Endpoint { get; init; }
    public string? InputFileId { get; init; }
    public string? OutputFileId { get; init; }
    public string? ErrorFileId { get; init; }
    public JsonElement? Errors { get; init; }
    public JsonElement? RequestCounts { get; init; }
}
public sealed record FineTuningRequest : ModelRequest
{
    public string TrainingFile { get; init; } = "";
    public string? ValidationFile { get; init; }
    public string? Suffix { get; init; }
    public object? Hyperparameters { get; init; }
    public object? Method { get; init; }
    public int? Seed { get; init; }
    public object? Integrations { get; init; }
}
public sealed record FineTuningJob : OpenAIObject
{
    public string Id { get; init; } = "";
    public string? Model { get; init; }
    public string? FineTunedModel { get; init; }
    public string? Status { get; init; }
    public JsonElement? Error { get; init; }
    public int? TrainedTokens { get; init; }
    public string[]? ResultFiles { get; init; }
}
public sealed record VectorStoreRequest : OpenAIObject
{
    public string? Name { get; init; }
    public string[]? FileIds { get; init; }
    public object? ExpiresAfter { get; init; }
    public object? ChunkingStrategy { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
}
public sealed record VectorStoreDto : OpenAIObject
{
    public string Id { get; init; } = "";
    public string? Name { get; init; }
    public string? Status { get; init; }
    public long? UsageBytes { get; init; }
    public JsonElement? FileCounts { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
}
public sealed record VectorStoreSearchRequest : OpenAIObject
{
    public object Query { get; init; } = "";
    public int? MaxNumResults { get; init; }
    public object? Filters { get; init; }
    public object? RankingOptions { get; init; }
    public bool? RewriteQuery { get; init; }
}

public sealed record ConversationRequest : OpenAIObject
{
    public object? Items { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
}
public sealed record ConversationDto : OpenAIObject
{
    public string Id { get; init; } = "";
    public string? Object { get; init; }
    public long? CreatedAt { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
}
public sealed record VectorStoreFileDto : OpenAIObject
{
    public string Id { get; init; } = "";
    public string? VectorStoreId { get; init; }
    public string? Status { get; init; }
    public long? UsageBytes { get; init; }
    public JsonElement? LastError { get; init; }
    public JsonElement? Attributes { get; init; }
}
public sealed record VectorStoreSearchResult : OpenAIObject
{
    public string? FileId { get; init; }
    public string? Filename { get; init; }
    public double? Score { get; init; }
    public JsonElement? Attributes { get; init; }
    public JsonElement? Content { get; init; }
}
