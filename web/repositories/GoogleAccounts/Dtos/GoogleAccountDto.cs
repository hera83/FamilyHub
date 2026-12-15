namespace web.Repositories.GoogleAccounts.Dtos;

/// <summary>A connected Google account.</summary>
public sealed record GoogleAccountDto
{
    /// <summary>The row's own id. Used in the log instead of the e-mail address.</summary>
    public Guid Id { get; init; }

    /// <summary>Google's stable user id ("sub"). The calendars' <c>AccountId</c>.</summary>
    public string GoogleUserId { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    /// <summary>The refresh token, encrypted with ASP.NET Data Protection. Never shown or logged.</summary>
    public string ProtectedRefreshToken { get; init; } = string.Empty;

    /// <summary>When the account was connected (UTC).</summary>
    public DateTime ConnectedAt { get; init; }

    /// <summary>Google no longer accepts the refresh token. The account must be connected again.</summary>
    public bool NeedsReconnect { get; init; }
}
