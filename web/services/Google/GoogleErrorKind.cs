namespace web.Services.Google;

/// <summary>What kind of problem a <see cref="GoogleException"/> is. The calendar decides its status from it.</summary>
public enum GoogleErrorKind
{
    /// <summary>Google:ClientId and Google:ClientSecret (or Google:KeyFile) are not set.</summary>
    NotConfigured,

    /// <summary>Google refused the OAuth client itself (wrong ClientId or ClientSecret).</summary>
    ClientRejected,

    /// <summary>Google refused the account's stored access (revoked, password changed). The account must be connected again.</summary>
    NeedsReconnect,

    /// <summary>The Calendar API refused the short-lived access token. A new one is fetched and the call tried once more.</summary>
    AccessTokenRejected,

    /// <summary>Google could not be reached, probably no internet.</summary>
    Unreachable,

    /// <summary>Google did not answer in time.</summary>
    Timeout,

    /// <summary>Google answered with an error (403, 404, 429, 5xx …).</summary>
    Rejected,

    /// <summary>Google's answer could not be read.</summary>
    InvalidResponse,
}
