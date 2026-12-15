namespace web.Services.Google.Dtos.OAuth;

/// <summary>What Google's sign-in page needs: where to send the browser back, and the values that tie the answer to this sign-in.</summary>
public sealed class AuthorizationUrlRequestDto
{
    /// <summary>…/kalender/google/callback on the address the browser opened Family Hub on.</summary>
    public required Uri RedirectUri { get; init; }

    /// <summary>A random value Google sends back unchanged.</summary>
    public required string State { get; init; }

    /// <summary>The PKCE secret. Only its SHA-256 (the code challenge) goes to the sign-in page.</summary>
    public required string CodeVerifier { get; init; }
}
