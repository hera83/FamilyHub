namespace web.Services.Google.Dtos.Calendars;

/// <summary>One page of the account's calendar list.</summary>
public sealed class CalendarListResponseDto
{
    public List<CalendarListEntryDto>? Items { get; init; }

    public string? NextPageToken { get; init; }
}
