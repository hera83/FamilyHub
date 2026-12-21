using System.Text.Json;
namespace web.Services.OpenAIService.Dtos;

public sealed record EmbeddingRequest : ModelRequest
{
    // string, string[], int[] or int[][].
    public object Input { get; init; } = "";
    public int? Dimensions { get; init; }
    public string? EncodingFormat { get; init; }
    public string? User { get; init; }
}
public sealed record EmbeddingData : OpenAIObject
{
    public int Index { get; init; }
    public JsonElement Embedding { get; init; }
    public float[] GetVector()
    {
        if (Embedding.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Request encoding_format=float to get numerical vectors.");
        return Embedding.EnumerateArray().Select(v => v.GetSingle()).ToArray();
    }
}
public sealed record EmbeddingResponse : OpenAIObject
{
    public string? Model { get; init; }
    public List<EmbeddingData> Data { get; init; } = [];
    public UsageDto? Usage { get; init; }
}
public sealed record SpeechRequest : ModelRequest
{
    public string Input { get; init; } = "";
    public object Voice { get; init; } = "";
    public string? Instructions { get; init; }
    public string? ResponseFormat { get; init; }
    public double? Speed { get; init; }
    public string? StreamFormat { get; init; }
}
/// <summary>Used for multipart audio. Additional fields allow vendor-specific parameters.</summary>
public sealed record AudioRequest
{
    public required ApiFile File { get; init; }
    public string? Model { get; init; }
    public string? Language { get; init; }
    public string? Prompt { get; init; }
    public string? ResponseFormat { get; init; }
    public double? Temperature { get; init; }
    public string[]? TimestampGranularities { get; init; }
    public Dictionary<string, string>? AdditionalFields { get; init; }
}
public sealed record AudioResponse : OpenAIObject
{
    public string? Text { get; init; }
    public string? Language { get; init; }
    public double? Duration { get; init; }
    public JsonElement? Segments { get; init; }
    public JsonElement? Words { get; init; }
    public UsageDto? Usage { get; init; }
}
public sealed record ImageRequest : ModelRequest
{
    public string Prompt { get; init; } = "";
    public int? N { get; init; }
    public string? Size { get; init; }
    public string? Quality { get; init; }
    public string? Style { get; init; }
    public string? Background { get; init; }
    public string? OutputFormat { get; init; }
    public int? OutputCompression { get; init; }
    public string? ResponseFormat { get; init; }
    public string? Moderation { get; init; }
    public string? User { get; init; }
    public bool? Stream { get; init; }
    public int? PartialImages { get; init; }
}
public sealed record ImageEditRequest
{
    public required IReadOnlyList<ApiFile> Images { get; init; }
    public ApiFile? Mask { get; init; }
    public string? Model { get; init; }
    public string Prompt { get; init; } = "";
    public string? Size { get; init; }
    public string? Quality { get; init; }
    public int? N { get; init; }
    public Dictionary<string, string>? AdditionalFields { get; init; }
}
public sealed record ImageData : OpenAIObject
{
    public string? Url { get; init; }
    public string? B64Json { get; init; }
    public string? RevisedPrompt { get; init; }
    public byte[] GetBytes() => Convert.FromBase64String(B64Json ??
        throw new InvalidOperationException("The response did not contain base64 image data."));
}
public sealed record ImageResponse : OpenAIObject
{
    public long? Created { get; init; }
    public List<ImageData> Data { get; init; } = [];
    public JsonElement? Usage { get; init; }
}
public sealed record ModerationRequest : ModelRequest
{
    public object Input { get; init; } = "";
}
public sealed record ModerationResult : OpenAIObject
{
    public bool Flagged { get; init; }
    public Dictionary<string, bool>? Categories { get; init; }
    public Dictionary<string, double>? CategoryScores { get; init; }
    public JsonElement? CategoryAppliedInputTypes { get; init; }
}
public sealed record ModerationResponse : OpenAIObject
{
    public string? Id { get; init; }
    public string? Model { get; init; }
    public List<ModerationResult> Results { get; init; } = [];
}
