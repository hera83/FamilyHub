using System.Text.Json.Serialization;

namespace web.Services.Google.Dtos.Errors;

/// <summary>An error from Google's token endpoint, e.g. <c>invalid_grant</c> or <c>invalid_client</c>.</summary>
public sealed class TokenErrorResponseDto
{
    [JsonPropertyName("error")]
    public string? Error { get; init; }
}
