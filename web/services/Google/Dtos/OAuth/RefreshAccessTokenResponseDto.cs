namespace web.Services.Google.Dtos.OAuth;

/// <summary>A new short-lived access token.</summary>
public sealed class RefreshAccessTokenResponseDto
{
    public string AccessToken { get; init; } = string.Empty;

    /// <summary>Seconds until the access token expires.</summary>
    public int ExpiresIn { get; init; }
}
