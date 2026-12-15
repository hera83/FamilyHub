using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using web.Services.Google.Dtos.Errors;
using web.Services.Google.Dtos.OAuth;

namespace web.Services.Google;

// Sign-in: authorization code with PKCE. See https://developers.google.com/identity/protocols/oauth2/web-server and …/oauth2/native-app.
public partial class GoogleService
{
    /// <summary>The narrowest scopes that let Family Hub list calendars and read, add and change events.</summary>
    public static readonly IReadOnlyList<string> Scopes =
    [
        "openid",
        "email",
        "https://www.googleapis.com/auth/calendar.calendarlist.readonly",
        "https://www.googleapis.com/auth/calendar.events",
    ];

    public async Task<Uri> CreateAuthorizationUrlAsync(AuthorizationUrlRequestDto request, CancellationToken cancellationToken = default)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        if (!settings.IsConfigured)
        {
            throw NotConfigured();
        }

        var query = new Dictionary<string, string>
        {
            ["client_id"] = settings.ClientId,
            ["redirect_uri"] = request.RedirectUri.ToString(),
            ["response_type"] = "code",
            ["scope"] = string.Join(' ', Scopes),
            ["access_type"] = "offline",
            // Always ask, so Google always returns a refresh token, also when an account is connected again.
            ["prompt"] = "consent select_account",
            ["state"] = request.State,
            ["code_challenge"] = CodeChallenge(request.CodeVerifier),
            ["code_challenge_method"] = "S256",
        };

        return new Uri($"{GoogleSettings.AuthorizationUrl}?{string.Join('&', query.Select(p => $"{p.Key}={Escape(p.Value)}"))}");
    }

    public async Task<ExchangeCodeResponseDto> ExchangeCodeAsync(ExchangeCodeRequestDto request, CancellationToken cancellationToken = default)
    {
        var response = await PostTokenAsync(settings => new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = request.Code,
            ["redirect_uri"] = request.RedirectUri.ToString(),
            ["client_id"] = settings.ClientId,
            ["client_secret"] = settings.ClientSecret,
            ["code_verifier"] = request.CodeVerifier,
        }, cancellationToken);

        if (string.IsNullOrEmpty(response.RefreshToken))
        {
            throw new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.InvalidResponse, "Google sendte ingen refresh token.");
        }

        var (accountId, email) = ReadIdToken(response.IdToken);
        return new ExchangeCodeResponseDto
        {
            AccountId = accountId,
            Email = email,
            RefreshToken = response.RefreshToken,
            AccessToken = AccessTokenOf(response),
            ExpiresIn = response.ExpiresIn,
        };
    }

    public async Task<RefreshAccessTokenResponseDto> RefreshAccessTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var response = await PostTokenAsync(settings => new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = settings.ClientId,
            ["client_secret"] = settings.ClientSecret,
        }, cancellationToken);

        return new RefreshAccessTokenResponseDto { AccessToken = AccessTokenOf(response), ExpiresIn = response.ExpiresIn };
    }

    private async Task<TokenResponseDto> PostTokenAsync(Func<GoogleSettings, Dictionary<string, string>> form, CancellationToken cancellationToken)
    {
        var (client, settings) = await CreateClientAsync(cancellationToken);
        using (client)
        {
            var message = new HttpRequestMessage(HttpMethod.Post, GoogleSettings.TokenUrl) { Content = new FormUrlEncodedContent(form(settings)) };
            using var response = await SendAsync(client, message, cancellationToken);
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
            {
                throw TokenError(await ReadTokenErrorAsync(response, cancellationToken), response.StatusCode);
            }

            await EnsureSuccessAsync(response, cancellationToken);
            return await ReadJsonAsync<TokenResponseDto>(response, cancellationToken);
        }
    }

    // The error code is all that is used. Google's description is not shown and never contains the tokens.
    private static async Task<string> ReadTokenErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var error = JsonSerializer.Deserialize<TokenErrorResponseDto>(await response.Content.ReadAsStringAsync(cancellationToken), JsonOptions);
            return error?.Error ?? response.StatusCode.ToString();
        }
        catch (JsonException)
        {
            return response.StatusCode.ToString();
        }
    }

    /// <summary>
    /// invalid_client: Google does not know the app's own client (Google:ClientId or Google:ClientSecret is wrong), so connecting the
    /// account again would not help. Everything else (invalid_grant: revoked, expired, password changed, app still in "Testing") means
    /// the account's stored access is gone.
    /// </summary>
    internal static GoogleException TokenError(string error, HttpStatusCode upstreamStatusCode) => error == "invalid_client"
        ? new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.ClientRejected,
            "Google afviste appens egen nøgle (Google:ClientId og Google:ClientSecret, eller Google:KeyFile).", upstreamStatusCode)
        : new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.NeedsReconnect,
            $"Google afviste den gemte adgang ({error}). Kontoen skal forbindes igen.", upstreamStatusCode);

    private static string AccessTokenOf(TokenResponseDto response) =>
        response.AccessToken is { Length: > 0 } token
            ? token
            : throw new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.InvalidResponse, "Google sendte ingen access token.");

    private static GoogleException NotConfigured() =>
        new(HttpStatusCode.InternalServerError, GoogleErrorKind.NotConfigured,
            "Google:ClientId og Google:ClientSecret (eller Google:KeyFile) er ikke sat.");

    /// <summary>
    /// Reads "sub" and "email" from the id token. The token comes straight from Google's token endpoint over TLS,
    /// so its signature does not need to be checked (OpenID Connect Core 3.1.3.7).
    /// </summary>
    internal static (string AccountId, string Email) ReadIdToken(string? idToken)
    {
        var parts = idToken?.Split('.') ?? [];
        if (parts.Length < 2)
        {
            throw new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.InvalidResponse, "Google sendte ingen id token.");
        }

        try
        {
            using var payload = JsonDocument.Parse(Base64UrlDecode(parts[1]));
            var root = payload.RootElement;
            var sub = root.TryGetProperty("sub", out var s) ? s.GetString() : null;
            var email = root.TryGetProperty("email", out var e) ? e.GetString() : null;
            if (string.IsNullOrEmpty(sub))
            {
                throw new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.InvalidResponse, "Google-kontoen mangler et id.");
            }

            return (sub, email ?? sub);
        }
        catch (Exception ex) when (ex is JsonException or FormatException)
        {
            throw new GoogleException(HttpStatusCode.BadGateway, GoogleErrorKind.InvalidResponse, "Google sendte en id token, der ikke kan læses.");
        }
    }

    internal static string CodeChallenge(string verifier) => Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    private static string Base64UrlEncode(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string text)
    {
        var base64 = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '='));
    }
}
