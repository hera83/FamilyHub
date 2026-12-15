using System.Security.Cryptography;

namespace web.Managers.Calendars.Rules;

public static class GoogleSignIn
{
    /// <summary>How long Google's sign-in page may take before the attempt is forgotten.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    /// <summary>Google only redirects to https or to a loopback address (http is allowed for localhost only).</summary>
    public static bool CanSignInFrom(Uri baseUri) => baseUri.IsLoopback || baseUri.Scheme == Uri.UriSchemeHttps;

    /// <summary>A random, URL-safe value for state and the PKCE verifier.</summary>
    public static string RandomToken(int bytes) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
