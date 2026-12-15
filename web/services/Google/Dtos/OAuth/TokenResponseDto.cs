using System.Text.Json.Serialization;

namespace web.Services.Google.Dtos.OAuth;

/// <summary>The answer from Google's token endpoint (snake_case on the wire).</summary>
public sealed class TokenResponseDto
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; init; }

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; init; }

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; init; }

    [JsonPropertyName("id_token")]
    public string? IdToken { get; init; }
}
