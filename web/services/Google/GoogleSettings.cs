namespace web.Services.Google;

/// <summary>The Google OAuth client and how long a call may take. The addresses are Google's own and never change.</summary>
public class GoogleSettings
{
    public const string AuthorizationUrl = "https://accounts.google.com/o/oauth2/v2/auth";
    public const string TokenUrl = "https://oauth2.googleapis.com/token";
    public const string CalendarApiBaseUrl = "https://www.googleapis.com/calendar/v3/";

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    public int RequestTimeoutSeconds { get; set; } = 30;

    /// <summary>Both halves of the OAuth client are there.</summary>
    public bool IsConfigured => ClientId.Length > 0 && ClientSecret.Length > 0;
}
