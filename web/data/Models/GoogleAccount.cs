namespace web.Data.Models;

/// <summary>A connected Google account. The refresh token is encrypted with ASP.NET Data Protection (keys in DataProtectionKeys).</summary>
public class GoogleAccount : EntityBase
{
    public const int MaxGoogleUserIdLength = 255;
    public const int MaxEmailLength = 320;
    public const int MaxProtectedRefreshTokenLength = 4000;

    /// <summary>Google's stable user id ("sub"). Unique: the same account connected again replaces the row.</summary>
    public string GoogleUserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string ProtectedRefreshToken { get; set; } = string.Empty;

    /// <summary>When the account was connected (UTC).</summary>
    public DateTime ConnectedAt { get; set; }

    /// <summary>Google no longer accepts the refresh token (revoked, password changed …).</summary>
    public bool NeedsReconnect { get; set; }
}
