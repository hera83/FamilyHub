using web.Services.Google.Dtos.Calendars;

namespace web.Services.Google;

// The account's calendar list (Calendar API v3, calendarList).
public partial class GoogleService
{
    private const string CalendarFields = "items(id,summary,summaryOverride,accessRole,primary,selected,hidden),nextPageToken";

    public async Task<List<CalendarListEntryDto>> ListCalendarsAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        var result = new List<CalendarListEntryDto>();
        string? pageToken = null;
        do
        {
            var endpoint = $"users/me/calendarList?minAccessRole=reader&showHidden=false&maxResults=250&fields={Escape(CalendarFields)}{PageParameter(pageToken)}";
            var page = await GetAsync<CalendarListResponseDto>(accessToken, endpoint, cancellationToken);
            result.AddRange(page.Items ?? []);
            pageToken = page.NextPageToken;
        }
        while (!string.IsNullOrEmpty(pageToken));

        return result;
    }
}
