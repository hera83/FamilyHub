using web.Services.Google.Dtos.Calendars;
using web.Services.Google.Dtos.Events;
using web.Services.Google.Dtos.OAuth;

namespace web.Services.Google.Interfaces;

/// <summary>Google sign-in (OAuth 2.0 with PKCE) and the few Calendar API v3 calls Family Hub needs. Stateless.</summary>
public interface IGoogleService
{
    /// <summary>The OAuth client is set up (Google:ClientId and Google:ClientSecret, or Google:KeyFile).</summary>
    Task<bool> IsConfiguredAsync(CancellationToken cancellationToken = default);

    /// <summary>Google's sign-in page for <paramref name="request"/>. Asks for the narrow calendar scopes and always for consent.</summary>
    Task<Uri> CreateAuthorizationUrlAsync(AuthorizationUrlRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Exchanges the one-time code from the sign-in page for tokens and reads who signed in.</summary>
    Task<ExchangeCodeResponseDto> ExchangeCodeAsync(ExchangeCodeRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>A new access token. Kind <see cref="GoogleErrorKind.NeedsReconnect"/> when the refresh token is no longer valid.</summary>
    Task<RefreshAccessTokenResponseDto> RefreshAccessTokenAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>All calendars the account can read (all pages).</summary>
    Task<List<CalendarListEntryDto>> ListCalendarsAsync(string accessToken, CancellationToken cancellationToken = default);

    /// <summary>Events touching [<paramref name="from"/>, <paramref name="to"/>), recurring events expanded (all pages).</summary>
    Task<List<EventDto>> ListEventsAsync(string accessToken, string calendarId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);

    Task<EventDto> InsertEventAsync(string accessToken, string calendarId, InsertEventRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Changes only what is sent. For an occurrence of a recurring event, only that occurrence changes. Nobody is notified.</summary>
    Task<EventDto> PatchEventAsync(string accessToken, string calendarId, string eventId, PatchEventRequestDto request, CancellationToken cancellationToken = default);

    /// <summary>Deletes the event (or this occurrence). Already gone counts as done. Nobody is notified.</summary>
    Task DeleteEventAsync(string accessToken, string calendarId, string eventId, CancellationToken cancellationToken = default);
}
