using System.Globalization;
using System.Net;
using web.Services.Google.Dtos.Events;

namespace web.Services.Google;

// Events in one calendar (Calendar API v3, events). Changes never notify guests (sendUpdates=none).
public partial class GoogleService
{
    private const string OneEventFields = "id,status,summary,location,description,start,end,eventType,recurringEventId,organizer(self),guestsCanModify,locked";
    private const string EventFields = $"items({OneEventFields}),nextPageToken";

    public async Task<List<EventDto>> ListEventsAsync(string accessToken, string calendarId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default)
    {
        var result = new List<EventDto>();
        string? pageToken = null;
        do
        {
            var endpoint = $"calendars/{Escape(calendarId)}/events?singleEvents=true&orderBy=startTime&maxResults=2500"
                + $"&timeMin={Escape(Rfc3339(from))}&timeMax={Escape(Rfc3339(to))}"
                + $"&fields={Escape(EventFields)}{PageParameter(pageToken)}";
            var page = await GetAsync<EventListResponseDto>(accessToken, endpoint, cancellationToken);
            result.AddRange(page.Items ?? []);
            pageToken = page.NextPageToken;
        }
        while (!string.IsNullOrEmpty(pageToken));

        return result;
    }

    public Task<EventDto> InsertEventAsync(string accessToken, string calendarId, InsertEventRequestDto request, CancellationToken cancellationToken = default) =>
        SendJsonAsync<InsertEventRequestDto, EventDto>(HttpMethod.Post, accessToken,
            $"calendars/{Escape(calendarId)}/events?fields={Escape(OneEventFields)}", request, cancellationToken);

    public Task<EventDto> PatchEventAsync(string accessToken, string calendarId, string eventId, PatchEventRequestDto request, CancellationToken cancellationToken = default) =>
        SendJsonAsync<PatchEventRequestDto, EventDto>(HttpMethod.Patch, accessToken,
            $"calendars/{Escape(calendarId)}/events/{Escape(eventId)}?sendUpdates=none&fields={Escape(OneEventFields)}", request, cancellationToken);

    public async Task DeleteEventAsync(string accessToken, string calendarId, string eventId, CancellationToken cancellationToken = default)
    {
        var (client, _) = await CreateClientAsync(cancellationToken);
        using (client)
        {
            var message = WithToken(new HttpRequestMessage(HttpMethod.Delete, $"calendars/{Escape(calendarId)}/events/{Escape(eventId)}?sendUpdates=none"), accessToken);
            using var response = await SendAsync(client, message, cancellationToken);
            if (response.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                return;
            }

            await EnsureSuccessAsync(response, cancellationToken);
        }
    }

    /// <summary>RFC 3339 with the offset, as the Calendar API wants it.</summary>
    public static string Rfc3339(DateTimeOffset value) => value.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
}
