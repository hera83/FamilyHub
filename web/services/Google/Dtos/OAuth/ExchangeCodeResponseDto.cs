namespace web.Services.Google.Dtos.OAuth;

/// <summary>A completed sign-in: who signed in and the tokens.</summary>
public sealed class ExchangeCodeResponseDto
{
    /// <summary>Google's stable user id ("sub").</summary>
    public string AccountId { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string RefreshToken { get; init; } = string.Empty;

    public string AccessToken { get; init; } = string.Empty;

    /// <summary>Seconds until the access token expires.</summary>
    public int ExpiresIn { get; init; }
}
