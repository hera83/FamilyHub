using System.Text.Json;
using System.Text.Json.Serialization;

namespace web.Services.OpenAIService.Dtos;

/// <summary>Unknown provider fields are retained and can also be supplied on requests.</summary>
public abstract record OpenAIObject
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}

public abstract record ModelRequest : OpenAIObject
{
    public string? Model { get; init; }
}

public sealed record UsageDto : OpenAIObject
{
    public int? PromptTokens { get; init; }
    public int? CompletionTokens { get; init; }
    public int? InputTokens { get; init; }
    public int? OutputTokens { get; init; }
    public int? TotalTokens { get; init; }
    public JsonElement? PromptTokensDetails { get; init; }
    public JsonElement? CompletionTokensDetails { get; init; }
    public JsonElement? InputTokensDetails { get; init; }
    public JsonElement? OutputTokensDetails { get; init; }
}

public sealed record ListResponse<T> : OpenAIObject
{
    public string? Object { get; init; }
    public List<T> Data { get; init; } = [];
    public bool? HasMore { get; init; }
    public string? FirstId { get; init; }
    public string? LastId { get; init; }
}

public sealed record ModelDto : OpenAIObject
{
    public string Id { get; init; } = "";
    public string? Object { get; init; }
    public long? Created { get; init; }
    public string? OwnedBy { get; init; }
}

public sealed record DeleteResponse : OpenAIObject
{
    public string? Id { get; init; }
    public string? Object { get; init; }
    public bool? Deleted { get; init; }
}

public sealed record ConnectionResult(bool Success, int? HttpStatus, int ModelCount, bool? DefaultModelFound, string? Message);

public sealed record ApiBinary(byte[] Data, string? ContentType, string? RequestId);

/// <summary>Caller owns the stream. Service leaves it open, but reads it from its current position.</summary>
public sealed record ApiFile(Stream Content, string FileName, string ContentType = "application/octet-stream");

public sealed record ApiStreamEvent(string? Event, string Data, string? Id = null)
{
    public bool IsDone => Data == "[DONE]";
    public T Deserialize<T>() => JsonSerializer.Deserialize<T>(Data, OpenAIJson.Options)
        ?? throw new JsonException("Null SSE payload.");
}

public static class OpenAIJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static JsonElement Element<T>(T value) => JsonSerializer.SerializeToElement(value, Options);

    internal static string? AsText(object? value) => value switch
    {
        string s => s,
        JsonElement { ValueKind: JsonValueKind.String } element => element.GetString(),
        _ => null
    };
}
