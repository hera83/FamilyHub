using System.Net;
using web.Services.SchoolCalendar.Dtos.Events;
using web.Services.SchoolCalendar.Interfaces;

namespace web.Services.SchoolCalendar;

/// <summary>
/// Light pattern with HTTP, adapted: every schedule has its own link, so there is no base address. The address comes with
/// each call, and the timeout is read from <c>SchoolCalendar:RequestTimeoutSeconds</c> on each call. A singleton (the
/// project's deviation 4) that takes a fresh client from the factory per call. The client logs nothing (Program.cs), because
/// the link holds a private key.
/// </summary>
public class SchoolCalendarService(IHttpClientFactory httpClientFactory, IConfiguration configuration) : ISchoolCalendarService
{
    public const string HttpClientName = "SchoolCalendar";

    /// <summary>A school calendar is a few hundred kilobytes – anything far bigger is not one (set on the HttpClient too).</summary>
    public const int MaxBytes = 10 * 1024 * 1024;

    public const int DefaultTimeoutSeconds = 30;

    public async Task<IReadOnlyList<IcsEventDto>> GetEventsAsync(Uri address, DateTimeOffset from, DateTimeOffset to, TimeZoneInfo fallbackZone, CancellationToken cancellationToken = default)
    {
        if (!address.IsAbsoluteUri || address.Scheme is not ("http" or "https"))
        {
            throw SchoolCalendarException.InvalidLink();
        }

        var text = await DownloadAsync(address, cancellationToken);
        try
        {
            return IcsParser.Parse(text, from, to, fallbackZone);
        }
        catch (IcsFormatException ex)
        {
            throw new SchoolCalendarException(HttpStatusCode.BadGateway, SchoolCalendarProblem.NotCalendar,
                "Linket giver ikke en kalender. Kopiér iCal-linket fra skolens kalender (fx »Hent kalender-URL« i Moodle).", innerException: ex);
        }
    }

    // Network failures and timeouts become 502/504, the school's answers their own codes (services.md rule 15).
    private async Task<string> DownloadAsync(Uri address, CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(HttpClientName);
        client.Timeout = TimeSpan.FromSeconds(TimeoutSeconds());
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.UserAgent.ParseAdd("FamilyHub/1.0");
            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                var status = response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden;
                throw new SchoolCalendarException(status, SchoolCalendarProblem.Rejected,
                    "Linket virker ikke længere. Hent et nyt link fra skolens kalender.", response.StatusCode);
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new SchoolCalendarException(HttpStatusCode.BadGateway, SchoolCalendarProblem.Offline,
                    "Skolens kalender svarede ikke. Prøv igen om lidt.", response.StatusCode);
            }

            if (response.Content.Headers.ContentLength > MaxBytes)
            {
                throw new SchoolCalendarException(HttpStatusCode.BadGateway, SchoolCalendarProblem.NotCalendar,
                    "Kalenderen er for stor til at blive hentet.", response.StatusCode);
            }

            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new SchoolCalendarException(HttpStatusCode.BadGateway, SchoolCalendarProblem.Offline,
                "Skolens kalender kunne ikke nås. Tjek forbindelsen, og prøv igen.", innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SchoolCalendarException(HttpStatusCode.GatewayTimeout, SchoolCalendarProblem.Offline,
                "Skolens kalender kunne ikke nås. Tjek forbindelsen, og prøv igen.", innerException: ex);
        }
    }

    private int TimeoutSeconds() =>
        int.TryParse(configuration["SchoolCalendar:RequestTimeoutSeconds"], out var seconds) && seconds > 0 ? seconds : DefaultTimeoutSeconds;
}
