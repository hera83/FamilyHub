using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using web.Managers.Calendars.Dtos;
using web.Repositories.CalendarSnapshots.Dtos;
using web.Services.Google.Dtos.Calendars;
using web.Services.Google.Dtos.Events;

namespace web.Managers.Calendars.Rules;

/// <summary>Translation between Google's calendars and events and Family Hub's. Pure functions, unit-tested.</summary>
public static partial class GoogleEventMapping
{
    public const int MaxDescriptionLength = 2000;

    public static CalendarSourceDto? ToSource(CalendarListEntryDto dto, string accountId)
    {
        if (string.IsNullOrEmpty(dto.Id))
        {
            return null;
        }

        var name = FirstText(dto.SummaryOverride, dto.Summary) ?? dto.Id;
        return new CalendarSourceDto
        {
            Id = dto.Id,
            AccountId = accountId,
            Name = name,
            CanWrite = dto.AccessRole is "owner" or "writer",
            IsPrimary = dto.Primary,
            SelectedInGoogle = dto.Selected && !dto.Hidden,
        };
    }

    public static CalendarEventDto? ToEvent(EventDto dto, string calendarId, TimeZoneInfo timeZone)
    {
        // Cancelled occurrences and Google's "working location" markers are not appointments.
        if (string.IsNullOrEmpty(dto.Id) || dto.Status == "cancelled" || dto.EventType == "workingLocation"
            || dto.Start is null || dto.End is null)
        {
            return null;
        }

        DateTimeOffset start, end;
        bool allDay;
        if (dto.Start.Date is { } startText && TryParseDate(startText, out var startDate))
        {
            allDay = true;
            var endDate = dto.End.Date is { } endText && TryParseDate(endText, out var parsedEnd) && parsedEnd > startDate ? parsedEnd : startDate.AddDays(1);
            start = LocalMidnight(startDate, timeZone);
            end = LocalMidnight(endDate, timeZone);
        }
        else if (dto.Start.DateTime is { } startTime && dto.End.DateTime is { } endTime)
        {
            allDay = false;
            start = TimeZoneInfo.ConvertTime(startTime, timeZone);
            end = TimeZoneInfo.ConvertTime(endTime < startTime ? startTime : endTime, timeZone);
        }
        else
        {
            return null;
        }

        return new CalendarEventDto
        {
            Id = dto.Id,
            CalendarId = calendarId,
            // Calendars shared as "free/busy only" come without a title.
            Title = Truncate(FirstText(dto.Summary) ?? "Optaget", CalendarEventDto.MaxTitleLength),
            Start = start,
            End = end,
            IsAllDay = allDay,
            Location = FirstText(dto.Location),
            Description = PlainText(dto.Description),
            RecurringEventId = FirstText(dto.RecurringEventId),
            Restriction = RestrictionOf(dto),
        };
    }

    // Birthdays come from Google Contacts and Gmail's events from the mails. Google refuses changes to them.
    private static EventRestriction RestrictionOf(EventDto dto) =>
        dto.Locked || dto.EventType is "birthday" or "fromGmail" ? EventRestriction.Locked
        : dto.Organizer is { Self: false } && !dto.GuestsCanModify ? EventRestriction.Invitation
        : EventRestriction.None;

    public static InsertEventRequestDto ToInsertRequest(CalendarEventDraft newEvent, TimeZoneInfo timeZone)
    {
        var title = CleanTitle(newEvent.Title);
        if (newEvent.IsAllDay)
        {
            var (startDate, endDate) = Dates(newEvent);
            return new InsertEventRequestDto
            {
                Summary = title,
                Start = new EventTimeRequestDto { Date = DateText(startDate) },
                End = new EventTimeRequestDto { Date = DateText(endDate) },
            };
        }

        var (start, end) = Times(newEvent, timeZone);
        return new InsertEventRequestDto
        {
            Summary = title,
            Start = new EventTimeRequestDto { DateTime = Rfc3339(start) },
            End = new EventTimeRequestDto { DateTime = Rfc3339(end) },
        };
    }

    /// <summary>
    /// The changes to an existing appointment: only what differs, so an untouched time keeps Google's own time zone.
    /// Switching between all-day and timed clears the other kind of time (null removes a field in a patch).
    /// </summary>
    public static PatchEventRequestDto ToPatchRequest(CalendarEventDto original, CalendarEventDraft changes, TimeZoneInfo timeZone)
    {
        var title = CleanTitle(changes.Title);
        var patch = new PatchEventRequestDto { Summary = title != original.Title ? title : null };

        if (changes.IsAllDay)
        {
            var (startDate, endDate) = Dates(changes);
            if (!original.IsAllDay || original.StartDate != startDate || original.EndDate != endDate)
            {
                patch = patch with
                {
                    Start = new PatchEventTimeRequestDto { Date = DateText(startDate) },
                    End = new PatchEventTimeRequestDto { Date = DateText(endDate) },
                };
            }
        }
        else
        {
            var (start, end) = Times(changes, timeZone);
            if (original.IsAllDay || original.Start != start || original.End != end)
            {
                patch = patch with
                {
                    Start = new PatchEventTimeRequestDto { DateTime = Rfc3339(start) },
                    End = new PatchEventTimeRequestDto { DateTime = Rfc3339(end) },
                };
            }
        }

        return patch;
    }

    /// <summary>Undo for a deletion: Google keeps deleted events as "cancelled" for a while, and this brings one back.</summary>
    public static PatchEventRequestDto RestoreRequest() => new() { Status = "confirmed" };

    private static string CleanTitle(string title) => Truncate(title.Trim(), CalendarEventDto.MaxTitleLength);

    private static (DateOnly Start, DateOnly EndExclusive) Dates(CalendarEventDraft draft) =>
        (draft.Date, draft.Date.AddDays(Math.Clamp(draft.Days, 1, 366)));

    private static (DateTimeOffset Start, DateTimeOffset End) Times(CalendarEventDraft draft, TimeZoneInfo timeZone)
    {
        var local = draft.Date.ToDateTime(draft.StartTime);
        var start = new DateTimeOffset(local, timeZone.GetUtcOffset(local));
        return (start, TimeZoneInfo.ConvertTime(start + draft.Duration, timeZone));
    }

    private static string DateText(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string Rfc3339(DateTimeOffset value) => value.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    public static DateTimeOffset LocalMidnight(DateOnly date, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, timeZone.GetUtcOffset(local));
    }

    /// <summary>Google descriptions may contain simple HTML. Shown as plain text with line breaks.</summary>
    public static string? PlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var text = LineBreakTags().Replace(html, "\n");
        text = Tags().Replace(text, "");
        text = WebUtility.HtmlDecode(text);
        text = ManyBlankLines().Replace(text.Replace("\r\n", "\n"), "\n\n").Trim();
        return text.Length == 0 ? null : Truncate(text, MaxDescriptionLength);
    }

    private static bool TryParseDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string? FirstText(params string?[] values) =>
        values.Select(v => v?.Trim()).FirstOrDefault(v => !string.IsNullOrEmpty(v));

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max].TrimEnd() + "…";

    [GeneratedRegex(@"<\s*(br|/p|/div|/li)\s*/?\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakTags();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\n\s*\n(\s*\n)+")]
    private static partial Regex ManyBlankLines();
}
