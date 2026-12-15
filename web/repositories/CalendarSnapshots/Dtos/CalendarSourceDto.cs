namespace web.Repositories.CalendarSnapshots.Dtos;

/// <summary>A calendar found in a connected Google account.</summary>
public sealed record CalendarSourceDto
{
    /// <summary>Google's calendar id, e.g. an e-mail address or "abc123@group.calendar.google.com".</summary>
    public required string Id { get; init; }

    /// <summary>The Google account the calendar is read through (its <c>GoogleUserId</c>).</summary>
    public required string AccountId { get; init; }

    public required string Name { get; init; }

    /// <summary>The account may add and change events (owner or writer).</summary>
    public bool CanWrite { get; init; }

    /// <summary>The account's own main calendar.</summary>
    public bool IsPrimary { get; init; }

    /// <summary>Shown in Google Calendar itself. Used as the default when the calendar is first found.</summary>
    public bool SelectedInGoogle { get; init; }
}
