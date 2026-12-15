namespace web.Services.Google.Dtos.OAuth;

/// <summary>The one-time code from the sign-in page and the values from the same sign-in.</summary>
public sealed class ExchangeCodeRequestDto
{
    public required string Code { get; init; }

    public required Uri RedirectUri { get; init; }

    public required string CodeVerifier { get; init; }
}
